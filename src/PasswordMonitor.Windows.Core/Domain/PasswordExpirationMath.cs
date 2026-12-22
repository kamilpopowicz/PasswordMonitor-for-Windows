using System.Globalization;

namespace PasswordMonitor.Windows.Core.Domain;

public static class PasswordExpirationMath
{
    public static PasswordStatusSeverity StatusSeverity(int daysRemaining, int warningThreshold = 7)
    {
        int effectiveWarning = Math.Max(1, warningThreshold);
        int criticalCutoff = Math.Min(3, effectiveWarning);

        if (daysRemaining <= criticalCutoff)
        {
            return PasswordStatusSeverity.Critical;
        }

        if (daysRemaining <= effectiveWarning)
        {
            return PasswordStatusSeverity.Warning;
        }

        return PasswordStatusSeverity.Healthy;
    }

    public static int EffectiveWarningThreshold(
        DateTimeOffset expirationDate,
        int baseThreshold = 7,
        WorkdayAlertConfig? workdayConfig = null,
        TimeZoneInfo? timeZone = null,
        CultureInfo? culture = null)
    {
        return HolidayCalendarProvider.EffectiveWarningThreshold(
            expirationDate,
            baseThreshold,
            workdayConfig ?? WorkdayAlertConfig.Defaults,
            timeZone,
            culture);
    }

    public static PasswordStatusSeverity StatusSeverity(
        DateTimeOffset expirationDate,
        DateTimeOffset referenceDate,
        int warningThreshold = 7,
        WorkdayAlertConfig? workdayConfig = null,
        TimeZoneInfo? timeZone = null,
        CultureInfo? culture = null)
    {
        int remaining = DaysRemaining(expirationDate, referenceDate, timeZone);
        int effectiveThreshold = EffectiveWarningThreshold(
            expirationDate,
            warningThreshold,
            workdayConfig,
            timeZone,
            culture);
        return StatusSeverity(remaining, effectiveThreshold);
    }

    public static double RemainingProgress(
        DateTimeOffset lastSetDate,
        DateTimeOffset expiryDate,
        DateTimeOffset referenceDate)
    {
        double totalSeconds = (expiryDate - lastSetDate).TotalSeconds;
        if (totalSeconds <= 0)
        {
            return 0.0;
        }

        double remainingSeconds = (expiryDate - referenceDate).TotalSeconds;
        return Math.Clamp(remainingSeconds / totalSeconds, 0.0, 1.0);
    }

    public static int DaysRemaining(
        DateTimeOffset expirationDate,
        DateTimeOffset referenceDate,
        TimeZoneInfo? timeZone = null)
    {
        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        DateTime expLocal = TimeZoneInfo.ConvertTime(expirationDate, tz).DateTime;
        DateTime refLocal = TimeZoneInfo.ConvertTime(referenceDate, tz).DateTime;

        // Matches Calendar.dateComponents([.day], from: referenceDate, to: expirationDate).day
        TimeSpan diff = expLocal - refLocal;
        return (int)Math.Truncate(diff.TotalDays);
    }

    /// <summary>
    /// Weekend Guard: returns true when expiration falls between Friday 16:00:00 and Monday 08:00:00 inclusive.
    /// </summary>
    public static bool IsWeekendExpiryWindow(DateTimeOffset expirationDate, TimeZoneInfo? timeZone = null)
    {
        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        DateTime local = TimeZoneInfo.ConvertTime(expirationDate, tz).DateTime;

        return local.DayOfWeek switch
        {
            DayOfWeek.Friday => local.Hour >= 16,
            DayOfWeek.Saturday or DayOfWeek.Sunday => true,
            DayOfWeek.Monday => local.Hour < 8 || (local.Hour == 8 && local.Minute == 0 && local.Second == 0),
            _ => false
        };
    }

    public static PasswordExpirationDisplay ExpirationDisplay(
        DateTimeOffset expirationDate,
        CultureInfo culture,
        TimeZoneInfo? timeZone = null)
    {
        ArgumentNullException.ThrowIfNull(culture);

        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        DateTime local = TimeZoneInfo.ConvertTime(expirationDate, tz).DateTime;

        string rawWeekday = local.ToString("dddd", culture);
        string capitalizedWeekday = rawWeekday.Length > 0
            ? $"{char.ToUpper(rawWeekday[0], culture)}{rawWeekday[1..]}"
            : rawWeekday;

        bool isPolish = culture.TwoLetterISOLanguageName.Equals("pl", StringComparison.OrdinalIgnoreCase);
        string dateFormat = isPolish ? "d MMM yyyy, HH:mm" : "MMM d, yyyy, HH:mm";
        string dateTimeText = local.ToString(dateFormat, culture);

        return new PasswordExpirationDisplay(
            WeekdayText: capitalizedWeekday,
            DateTimeText: dateTimeText,
            IsWeekendWindow: IsWeekendExpiryWindow(expirationDate, tz));
    }

    public static RemainingDisplayUnit RemainingUnit(
        DateTimeOffset expirationDate,
        DateTimeOffset referenceDate,
        TimeZoneInfo? timeZone = null)
    {
        double intervalSeconds = (expirationDate - referenceDate).TotalSeconds;
        if (intervalSeconds <= 0)
        {
            return new RemainingDisplayUnit(
                RemainingUnitKind.Days,
                DaysRemaining(expirationDate, referenceDate, timeZone));
        }

        if (intervalSeconds < 3600)
        {
            int minutes = Math.Max(1, (int)Math.Ceiling(intervalSeconds / 60.0));
            return new RemainingDisplayUnit(RemainingUnitKind.Minutes, minutes);
        }

        if (intervalSeconds < 86400)
        {
            int hours = (int)Math.Floor(intervalSeconds / 3600.0);
            return new RemainingDisplayUnit(RemainingUnitKind.Hours, hours);
        }

        int days = Math.Max(1, DaysRemaining(expirationDate, referenceDate, timeZone));
        return new RemainingDisplayUnit(RemainingUnitKind.Days, days);
    }
}
