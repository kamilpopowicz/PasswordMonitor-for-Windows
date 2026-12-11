using System.Globalization;
using PasswordMonitor.Windows.Core.Settings;

namespace PasswordMonitor.Windows.Core.Scheduling;

public sealed record ScheduledSlot(
    DateTimeOffset TriggerAtUtc,
    string SlotKey);

public static class BackgroundSchedulePlanner
{
    public static ScheduledSlot ComputeNextDailySlot(
        string notificationTimeRaw,
        DateTimeOffset nowUtc,
        TimeZoneInfo? timeZone = null)
    {
        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        if (!SettingsValidator.TryParseHourMinute(notificationTimeRaw, out TimeOnly targetTime))
        {
            targetTime = new TimeOnly(9, 0);
        }

        DateTimeOffset localNow = TimeZoneInfo.ConvertTime(nowUtc, tz);
        DateTime candidateLocal = localNow.Date.Add(targetTime.ToTimeSpan());
        if (candidateLocal <= localNow.DateTime)
        {
            candidateLocal = candidateLocal.AddDays(1);
        }

        candidateLocal = ResolveDstAmbiguityOrInvalid(candidateLocal, tz);
        DateTimeOffset triggerUtc = new DateTimeOffset(candidateLocal, tz.GetUtcOffset(candidateLocal)).ToUniversalTime();
        string slotKey = BuildSlotKey(DateOnly.FromDateTime(candidateLocal), targetTime);
        return new ScheduledSlot(triggerUtc, slotKey);
    }

    public static ScheduledSlot? DetectMissedSlotAfterWake(
        string notificationTimeRaw,
        DateTimeOffset lastActiveUtc,
        DateTimeOffset wakeUtc,
        TimeZoneInfo? timeZone = null)
    {
        if (wakeUtc <= lastActiveUtc)
        {
            return null;
        }

        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        if (!SettingsValidator.TryParseHourMinute(notificationTimeRaw, out TimeOnly targetTime))
        {
            return null;
        }

        DateTimeOffset localWake = TimeZoneInfo.ConvertTime(wakeUtc, tz);
        DateTime todaySlotLocal = ResolveDstAmbiguityOrInvalid(localWake.Date.Add(targetTime.ToTimeSpan()), tz);
        DateTimeOffset todaySlotUtc = new DateTimeOffset(todaySlotLocal, tz.GetUtcOffset(todaySlotLocal)).ToUniversalTime();

        if (todaySlotUtc > lastActiveUtc && todaySlotUtc <= wakeUtc)
        {
            return new ScheduledSlot(todaySlotUtc, BuildSlotKey(DateOnly.FromDateTime(todaySlotLocal), targetTime));
        }

        return null;
    }

    private static DateTime ResolveDstAmbiguityOrInvalid(DateTime localDateTime, TimeZoneInfo tz)
    {
        if (tz.IsInvalidTime(localDateTime))
        {
            return localDateTime.AddHours(1);
        }

        return localDateTime;
    }

    private static string BuildSlotKey(DateOnly date, TimeOnly time)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0:yyyy-MM-dd}@{1:HH:mm}",
            date,
            time);
    }
}
