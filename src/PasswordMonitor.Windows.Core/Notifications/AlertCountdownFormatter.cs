using System.Globalization;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Localization;

namespace PasswordMonitor.Windows.Core.Notifications;

public sealed record TwoLineCountdown(
    string DaysLine,
    string ClockLine,
    bool IsExpired);

/// <summary>
/// Produces the strict two-line modal expiration countdown matching macOS v1.7+ parity:
/// Line 1: day count only.
/// Line 2: HH:mm:ss only.
/// </summary>
public static class AlertCountdownFormatter
{
    public static TwoLineCountdown Format(
        DateTimeOffset expirationUtc,
        DateTimeOffset nowUtc,
        bool isPolish,
        string dayOnePattern,
        string dayFewPattern,
        string dayManyPattern,
        string expiredLabel)
    {
        TimeSpan remaining = expirationUtc - nowUtc;
        if (remaining <= TimeSpan.Zero)
        {
            return new TwoLineCountdown(expiredLabel, "00:00:00", IsExpired: true);
        }

        int totalDays = (int)Math.Floor(remaining.TotalDays);
        string pattern = PolishPluralFormatter.SelectForm(totalDays, isPolish, dayOnePattern, dayFewPattern, dayManyPattern);
        string daysLine = string.Format(CultureInfo.InvariantCulture, pattern, totalDays);

        string clockLine = string.Format(
            CultureInfo.InvariantCulture,
            "{0:D2}:{1:D2}:{2:D2}",
            remaining.Hours,
            remaining.Minutes,
            remaining.Seconds);

        return new TwoLineCountdown(daysLine, clockLine, IsExpired: false);
    }
}
