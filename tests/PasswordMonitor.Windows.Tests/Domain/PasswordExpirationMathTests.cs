using System.Globalization;
using PasswordMonitor.Windows.Core.Domain;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Domain;

public sealed class PasswordExpirationMathTests
{
    [Theory]
    [Trait("Tier", "Unit")]
    [InlineData(2026, 12, 11, 15, 59, 59, false)] // Friday 15:59:59 -> NOT weekend
    [InlineData(2026, 12, 11, 16, 0, 0, true)]    // Friday 16:00:00 -> Weekend Guard
    [InlineData(2026, 12, 12, 12, 0, 0, true)]    // Saturday -> Weekend Guard
    [InlineData(2026, 12, 13, 23, 59, 59, true)]  // Sunday -> Weekend Guard
    [InlineData(2026, 12, 14, 7, 59, 59, true)]   // Monday 07:59:59 -> Weekend Guard
    [InlineData(2026, 12, 14, 8, 0, 0, true)]     // Monday 08:00:00 inclusive -> Weekend Guard
    [InlineData(2026, 12, 14, 8, 0, 1, false)]    // Monday 08:00:01 -> NOT weekend
    [InlineData(2026, 12, 15, 10, 0, 0, false)]   // Tuesday -> NOT weekend
    public void IsWeekendExpiryWindow_MatchesMacOsBoundaryRules(
        int year, int month, int day, int hour, int minute, int second, bool expected)
    {
        var date = new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.Zero);
        Assert.Equal(expected, PasswordExpirationMath.IsWeekendExpiryWindow(date, TimeZoneInfo.Utc));
    }

    [Theory]
    [Trait("Tier", "Unit")]
    [InlineData(30, 7, PasswordStatusSeverity.Healthy)]
    [InlineData(8, 7, PasswordStatusSeverity.Healthy)]
    [InlineData(7, 7, PasswordStatusSeverity.Warning)]
    [InlineData(4, 7, PasswordStatusSeverity.Warning)]
    [InlineData(3, 7, PasswordStatusSeverity.Critical)]
    [InlineData(0, 7, PasswordStatusSeverity.Critical)]
    [InlineData(-2, 7, PasswordStatusSeverity.Critical)]
    [InlineData(2, 2, PasswordStatusSeverity.Critical)] // criticalCutoff = min(3, 2) = 2
    public void StatusSeverity_MatchesMacOsThresholds(int daysRemaining, int warningThreshold, PasswordStatusSeverity expected)
    {
        Assert.Equal(expected, PasswordExpirationMath.StatusSeverity(daysRemaining, warningThreshold));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void RemainingProgress_ClampsBetweenZeroAndOne()
    {
        var start = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(30);

        Assert.Equal(1.0, PasswordExpirationMath.RemainingProgress(start, end, start.AddDays(-1)), precision: 5);
        Assert.Equal(0.5, PasswordExpirationMath.RemainingProgress(start, end, start.AddDays(15)), precision: 5);
        Assert.Equal(0.0, PasswordExpirationMath.RemainingProgress(start, end, end.AddDays(2)), precision: 5);
        Assert.Equal(0.0, PasswordExpirationMath.RemainingProgress(end, start, start), precision: 5);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void RemainingUnit_SwitchesBetweenDaysHoursAndMinutes()
    {
        var now = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

        Assert.Equal(new RemainingDisplayUnit(RemainingUnitKind.Minutes, 1), PasswordExpirationMath.RemainingUnit(now.AddSeconds(15), now, TimeZoneInfo.Utc));
        Assert.Equal(new RemainingDisplayUnit(RemainingUnitKind.Minutes, 45), PasswordExpirationMath.RemainingUnit(now.AddMinutes(45), now, TimeZoneInfo.Utc));
        Assert.Equal(new RemainingDisplayUnit(RemainingUnitKind.Hours, 5), PasswordExpirationMath.RemainingUnit(now.AddHours(5).AddMinutes(20), now, TimeZoneInfo.Utc));
        Assert.Equal(new RemainingDisplayUnit(RemainingUnitKind.Days, 3), PasswordExpirationMath.RemainingUnit(now.AddDays(3).AddHours(2), now, TimeZoneInfo.Utc));
        Assert.Equal(new RemainingDisplayUnit(RemainingUnitKind.Days, -2), PasswordExpirationMath.RemainingUnit(now.AddDays(-2), now, TimeZoneInfo.Utc));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void ExpirationDisplay_FormatsEnglishAndPolishWithWeekendFlag()
    {
        var fridayEvening = new DateTimeOffset(2026, 12, 11, 18, 30, 0, TimeSpan.Zero);

        PasswordExpirationDisplay en = PasswordExpirationMath.ExpirationDisplay(
            fridayEvening,
            CultureInfo.GetCultureInfo("en-US"),
            TimeZoneInfo.Utc);
        Assert.Equal("Friday", en.WeekdayText);
        Assert.True(en.IsWeekendWindow);
        Assert.Contains("18:30", en.DateTimeText, StringComparison.Ordinal);

        PasswordExpirationDisplay pl = PasswordExpirationMath.ExpirationDisplay(
            fridayEvening,
            CultureInfo.GetCultureInfo("pl-PL"),
            TimeZoneInfo.Utc);
        Assert.True(char.IsUpper(pl.WeekdayText[0]));
        Assert.True(pl.IsWeekendWindow);
        Assert.Contains("18:30", pl.DateTimeText, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void WindowsFileTimeConverter_HandlesNormalZeroAndNeverExpires()
    {
        var expected = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        long fileTime = expected.ToFileTime();

        FileTimeConversionResult normal = WindowsFileTimeConverter.ConvertPwdLastSet(fileTime);
        Assert.Equal(PasswordAccountFlag.Normal, normal.AccountFlag);
        Assert.Equal(expected, normal.UtcDateTime);

        FileTimeConversionResult mustChange = WindowsFileTimeConverter.ConvertPwdLastSet(0);
        Assert.Equal(PasswordAccountFlag.MustChangeAtNextLogon, mustChange.AccountFlag);
        Assert.Null(mustChange.UtcDateTime);

        FileTimeConversionResult neverByUac = WindowsFileTimeConverter.ConvertPwdLastSet(fileTime, WindowsFileTimeConverter.DontExpirePasswordFlag);
        Assert.Equal(PasswordAccountFlag.NeverExpires, neverByUac.AccountFlag);

        FileTimeConversionResult neverBySentinel = WindowsFileTimeConverter.ConvertComputedExpiry(long.MaxValue);
        Assert.Equal(PasswordAccountFlag.NeverExpires, neverBySentinel.AccountFlag);
    }
}
