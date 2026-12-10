using PasswordMonitor.Windows.Core.Notifications;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Notifications;

public sealed class AlertCountdownFormatterTests
{
    [Fact]
    [Trait("Tier", "Unit")]
    public void Format_ProducesStrictTwoLineCountdownAndHandlesExpired()
    {
        var now = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset exp = now.AddDays(2).AddHours(5).AddMinutes(7).AddSeconds(9);

        TwoLineCountdown pl = AlertCountdownFormatter.Format(exp, now, true, "{0} dzień", "{0} dni", "{0} dni", "Wygasło");
        Assert.False(pl.IsExpired);
        Assert.Equal("2 dni", pl.DaysLine);
        Assert.Equal("05:07:09", pl.ClockLine);

        TwoLineCountdown expired = AlertCountdownFormatter.Format(now.AddMinutes(-1), now, false, "{0} day", "{0} days", "{0} days", "Expired");
        Assert.True(expired.IsExpired);
        Assert.Equal("Expired", expired.DaysLine);
        Assert.Equal("00:00:00", expired.ClockLine);
    }
}
