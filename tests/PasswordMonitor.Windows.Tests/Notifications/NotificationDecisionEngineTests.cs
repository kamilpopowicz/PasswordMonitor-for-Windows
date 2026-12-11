using PasswordMonitor.Windows.Core.Notifications;
using PasswordMonitor.Windows.Core.Settings;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Notifications;

public sealed class NotificationDecisionEngineTests
{
    private static readonly DateTimeOffset MorningUtc = new(2026, 12, 10, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Tier", "Unit")]
    public void IsWithinQuietHours_HandlesMidnightCrossing()
    {
        Assert.True(NotificationDecisionEngine.IsWithinQuietHours(new TimeOnly(22, 0), "18:01", "05:59"));
        Assert.True(NotificationDecisionEngine.IsWithinQuietHours(new TimeOnly(3, 15), "18:01", "05:59"));
        Assert.False(NotificationDecisionEngine.IsWithinQuietHours(new TimeOnly(12, 0), "18:01", "05:59"));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void Evaluate_CheckNowBypassesGatesWithoutClearingExistingSnooze()
    {
        DateTimeOffset snoozeUntil = MorningUtc.AddHours(2);
        var state = new NotificationPersistedState(
            SnoozedUntilUtc: snoozeUntil,
            LastShownLocalDate: DateOnly.FromDateTime(MorningUtc.UtcDateTime));

        NotificationDecisionResult result = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            NotificationCheckReason.CheckNow,
            ExpirationUtc: MorningUtc.AddDays(3),
            Settings: AppSettings.Defaults,
            State: state,
            NowUtc: MorningUtc,
            IsAppWindowFocused: true,
            IsCriticalUpdateBlocking: false,
            TimeZone: TimeZoneInfo.Utc));

        Assert.True(result.ShouldNotify);
        Assert.Equal(snoozeUntil, result.UpdatedState.SnoozedUntilUtc);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void Evaluate_ScheduledTimeOverridesSnoozeAndShownTodayAndClearsSnooze()
    {
        var state = new NotificationPersistedState(
            SnoozedUntilUtc: MorningUtc.AddHours(2),
            LastShownLocalDate: DateOnly.FromDateTime(MorningUtc.UtcDateTime));

        NotificationDecisionResult first = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            NotificationCheckReason.ScheduledTime,
            ExpirationUtc: MorningUtc.AddDays(3),
            Settings: AppSettings.Defaults,
            State: state,
            NowUtc: MorningUtc,
            IsAppWindowFocused: false,
            IsCriticalUpdateBlocking: false,
            ScheduledSlotKey: "2026-12-10@09:30",
            TimeZone: TimeZoneInfo.Utc));

        Assert.True(first.ShouldNotify);
        Assert.Null(first.UpdatedState.SnoozedUntilUtc);
        Assert.Equal("2026-12-10@09:30", first.UpdatedState.LastClaimedScheduledSlotKey);

        // Second callback for the exact same scheduled slot must be deduplicated
        NotificationDecisionResult duplicate = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            NotificationCheckReason.ScheduledTime,
            ExpirationUtc: MorningUtc.AddDays(3),
            Settings: AppSettings.Defaults,
            State: first.UpdatedState,
            NowUtc: MorningUtc.AddSeconds(10),
            IsAppWindowFocused: false,
            IsCriticalUpdateBlocking: false,
            ScheduledSlotKey: "2026-12-10@09:30",
            TimeZone: TimeZoneInfo.Utc));

        Assert.False(duplicate.ShouldNotify);
        Assert.Equal(NotificationSuppressionReason.DuplicateSlotOrExpiryGuard, duplicate.SuppressionReason);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void Evaluate_CriticalUpdatePausesPasswordAlertsAndTestModeDoesNotMutateState()
    {
        var originalState = new NotificationPersistedState(SnoozedUntilUtc: MorningUtc.AddHours(1));

        NotificationDecisionResult paused = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            NotificationCheckReason.ScheduledTime,
            ExpirationUtc: MorningUtc.AddDays(1),
            Settings: AppSettings.Defaults,
            State: originalState,
            NowUtc: MorningUtc,
            IsAppWindowFocused: false,
            IsCriticalUpdateBlocking: true,
            TimeZone: TimeZoneInfo.Utc));
        Assert.False(paused.ShouldNotify);
        Assert.Equal(NotificationSuppressionReason.CriticalUpdatePaused, paused.SuppressionReason);

        NotificationDecisionResult test = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            NotificationCheckReason.Test,
            ExpirationUtc: MorningUtc.AddDays(2),
            Settings: AppSettings.Defaults,
            State: originalState,
            NowUtc: MorningUtc,
            IsAppWindowFocused: true,
            IsCriticalUpdateBlocking: true,
            TimeZone: TimeZoneInfo.Utc));
        Assert.True(test.ShouldNotify);
        Assert.Equal(originalState, test.UpdatedState);
    }
}
