using System.Globalization;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Settings;

namespace PasswordMonitor.Windows.Core.Notifications;

public enum NotificationCheckReason
{
    Automatic,
    ScheduledTime,
    CheckNow,
    Test
}

public enum NotificationSuppressionReason
{
    None,
    CriticalUpdatePaused,
    AboveWarningThreshold,
    AppWindowActive,
    QuietHoursActive,
    SnoozeActive,
    AlreadyShownToday,
    DuplicateSlotOrExpiryGuard,
    NoExpirationDate
}

public sealed record NotificationPersistedState(
    DateTimeOffset? SnoozedUntilUtc = null,
    DateOnly? LastShownLocalDate = null,
    string? LastClaimedScheduledSlotKey = null,
    DateTimeOffset? LastPresentedAtUtc = null,
    DateTimeOffset? LastPresentedExpirationUtc = null);

public sealed record NotificationDecisionInput(
    NotificationCheckReason Reason,
    DateTimeOffset? ExpirationUtc,
    AppSettings Settings,
    NotificationPersistedState State,
    DateTimeOffset NowUtc,
    bool IsAppWindowFocused,
    bool IsCriticalUpdateBlocking,
    string? ScheduledSlotKey = null,
    TimeZoneInfo? TimeZone = null,
    CultureInfo? Culture = null);

public sealed record NotificationDecisionResult(
    bool ShouldNotify,
    NotificationSuppressionReason SuppressionReason,
    NotificationPersistedState UpdatedState);

public static class NotificationDecisionEngine
{
    public static readonly TimeSpan DefaultSnoozeDuration = TimeSpan.FromHours(3);
    public static readonly TimeSpan DuplicateGuardWindow = TimeSpan.FromMinutes(2);

    public static bool IsWithinWarningThreshold(
        DateTimeOffset nowUtc,
        DateTimeOffset expirationUtc,
        int thresholdDays,
        WorkdayAlertConfig? workdayConfig = null,
        TimeZoneInfo? timeZone = null,
        CultureInfo? culture = null)
    {
        int daysRemaining = PasswordExpirationMath.DaysRemaining(expirationUtc, nowUtc, timeZone);
        int effectiveThreshold = PasswordExpirationMath.EffectiveWarningThreshold(
            expirationUtc,
            thresholdDays,
            workdayConfig,
            timeZone,
            culture);
        return daysRemaining <= effectiveThreshold;
    }

    public static bool IsWithinQuietHours(TimeOnly currentLocalTime, string quietStartRaw, string quietEndRaw)
    {
        if (!SettingsValidator.TryParseHourMinute(quietStartRaw, out TimeOnly start)
            || !SettingsValidator.TryParseHourMinute(quietEndRaw, out TimeOnly end))
        {
            return false;
        }

        if (start == end)
        {
            return false;
        }

        if (start < end)
        {
            return currentLocalTime >= start && currentLocalTime <= end;
        }

        // Crosses midnight (e.g., 18:01 -> 05:59)
        return currentLocalTime >= start || currentLocalTime <= end;
    }

    public static NotificationDecisionResult Evaluate(NotificationDecisionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.Reason == NotificationCheckReason.Test)
        {
            // Safe test mode never mutates real snooze/shownToday state.
            return new NotificationDecisionResult(true, NotificationSuppressionReason.None, input.State);
        }

        if (input.IsCriticalUpdateBlocking)
        {
            return new NotificationDecisionResult(false, NotificationSuppressionReason.CriticalUpdatePaused, input.State);
        }

        if (input.ExpirationUtc is null)
        {
            return new NotificationDecisionResult(false, NotificationSuppressionReason.NoExpirationDate, input.State);
        }

        TimeZoneInfo tz = input.TimeZone ?? TimeZoneInfo.Local;
        DateTime localNow = TimeZoneInfo.ConvertTime(input.NowUtc, tz).DateTime;
        DateOnly localToday = DateOnly.FromDateTime(localNow);
        TimeOnly localTime = TimeOnly.FromDateTime(localNow);

        if (!IsWithinWarningThreshold(
            input.NowUtc,
            input.ExpirationUtc.Value,
            input.Settings.WarningThresholdDays,
            input.Settings.ToWorkdayAlertConfig(),
            tz,
            input.Culture))
        {
            return new NotificationDecisionResult(false, NotificationSuppressionReason.AboveWarningThreshold, input.State);
        }

        // Scheduled slot duplicate guard (claim once per slot)
        if (input.Reason == NotificationCheckReason.ScheduledTime
            && !string.IsNullOrWhiteSpace(input.ScheduledSlotKey)
            && string.Equals(input.State.LastClaimedScheduledSlotKey, input.ScheduledSlotKey, StringComparison.Ordinal))
        {
            return new NotificationDecisionResult(false, NotificationSuppressionReason.DuplicateSlotOrExpiryGuard, input.State);
        }

        // Short-lived duplicate guard for the exact same expirationDate (only for Automatic/ScheduledTime)
        if (input.Reason != NotificationCheckReason.CheckNow
            && input.State.LastPresentedAtUtc.HasValue
            && input.State.LastPresentedExpirationUtc == input.ExpirationUtc
            && (input.NowUtc - input.State.LastPresentedAtUtc.Value) < DuplicateGuardWindow)
        {
            return new NotificationDecisionResult(false, NotificationSuppressionReason.DuplicateSlotOrExpiryGuard, input.State);
        }

        if (input.Reason == NotificationCheckReason.Automatic)
        {
            if (input.IsAppWindowFocused)
            {
                return new NotificationDecisionResult(false, NotificationSuppressionReason.AppWindowActive, input.State);
            }

            if (IsWithinQuietHours(localTime, input.Settings.QuietHoursStart, input.Settings.QuietHoursEnd))
            {
                return new NotificationDecisionResult(false, NotificationSuppressionReason.QuietHoursActive, input.State);
            }

            if (input.State.SnoozedUntilUtc.HasValue && input.NowUtc < input.State.SnoozedUntilUtc.Value)
            {
                return new NotificationDecisionResult(false, NotificationSuppressionReason.SnoozeActive, input.State);
            }

            if (input.State.LastShownLocalDate == localToday)
            {
                return new NotificationDecisionResult(false, NotificationSuppressionReason.AlreadyShownToday, input.State);
            }
        }

        // Manual CheckNow bypasses shownToday, active snooze, and quiet hours WITHOUT clearing existing snooze globally.
        if (input.Reason == NotificationCheckReason.CheckNow)
        {
            NotificationPersistedState checkNowState = input.State with
            {
                LastPresentedAtUtc = input.NowUtc,
                LastPresentedExpirationUtc = input.ExpirationUtc
            };
            return new NotificationDecisionResult(true, NotificationSuppressionReason.None, checkNowState);
        }

        // ScheduledTime overrides both shownToday and active snooze, clearing the old snooze so new snooze starts fresh.
        if (input.Reason == NotificationCheckReason.ScheduledTime)
        {
            NotificationPersistedState scheduledState = input.State with
            {
                SnoozedUntilUtc = null,
                LastShownLocalDate = localToday,
                LastClaimedScheduledSlotKey = input.ScheduledSlotKey ?? input.State.LastClaimedScheduledSlotKey,
                LastPresentedAtUtc = input.NowUtc,
                LastPresentedExpirationUtc = input.ExpirationUtc
            };
            return new NotificationDecisionResult(true, NotificationSuppressionReason.None, scheduledState);
        }

        NotificationPersistedState nextState = input.State with
        {
            LastShownLocalDate = localToday,
            LastPresentedAtUtc = input.NowUtc,
            LastPresentedExpirationUtc = input.ExpirationUtc
        };
        return new NotificationDecisionResult(true, NotificationSuppressionReason.None, nextState);
    }

    public static NotificationPersistedState ApplySnooze(
        NotificationPersistedState state,
        DateTimeOffset nowUtc,
        TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state with { SnoozedUntilUtc = nowUtc + (duration ?? DefaultSnoozeDuration) };
    }
}
