using System.Globalization;
using System.Text.Json;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Notifications;
using PasswordMonitor.Windows.Core.Settings;
using PasswordMonitor.Windows.Core.State;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Domain;

public sealed class HolidayCalendarProviderTests
{
    private static DateTimeOffset MakeUtc(int year, int month, int day, int hour = 10)
        => new(year, month, day, hour, 0, 0, TimeSpan.Zero);

    [Theory]
    [Trait("Tier", "Unit")]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    public void EasterSunday_MatchesKnownGregorianDates(int year, int expectedMonth, int expectedDay)
    {
        (int month, int day) = HolidayCalendarProvider.EasterSunday(year);
        Assert.Equal(expectedMonth, month);
        Assert.Equal(expectedDay, day);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void PolandChristmasEve_EffectiveFrom2025AndShiftsWithDefaultBuffer()
    {
        // PL: 24.12 became a public holiday in 2025
        Assert.False(HolidayCalendarProvider.IsPublicHoliday(new DateOnly(2024, 12, 24), HolidayRegion.Pl));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(new DateOnly(2025, 12, 24), HolidayRegion.Pl));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(new DateOnly(2026, 12, 24), HolidayRegion.Pl));

        // 2026-12-31 (Thu) - 7 days = 2026-12-24 (Thu, Christmas Eve - PL public holiday)
        // Last workday before 24.12 is Wed 23.12; +1 extra workday buffer = Tue 22.12 -> 9 days before 31.12
        DateTimeOffset expiry = MakeUtc(2026, 12, 31);
        var config = new WorkdayAlertConfig(isEnabled: true, region: HolidayRegion.Pl, extraWorkdayBuffer: 1);

        int effective = HolidayCalendarProvider.EffectiveWarningThreshold(expiry, 7, config, TimeZoneInfo.Utc);
        Assert.Equal(9, effective);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void PolandChristmasEve_WithZeroExtraBufferAndWhenDisabled()
    {
        DateTimeOffset expiry = MakeUtc(2026, 12, 31);

        var zeroBufferConfig = new WorkdayAlertConfig(isEnabled: true, region: HolidayRegion.Pl, extraWorkdayBuffer: 0);
        Assert.Equal(8, HolidayCalendarProvider.EffectiveWarningThreshold(expiry, 7, zeroBufferConfig, TimeZoneInfo.Utc));

        var disabledConfig = new WorkdayAlertConfig(isEnabled: false, region: HolidayRegion.Pl, extraWorkdayBuffer: 1);
        Assert.Equal(7, HolidayCalendarProvider.EffectiveWarningThreshold(expiry, 7, disabledConfig, TimeZoneInfo.Utc));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void MondayHoliday_SkipsWeekendAndAppliesExtraWorkdayBuffer()
    {
        // 2026-04-13 (Mon) - 7 days = 2026-04-06 (Easter Monday in PL)
        // Skips 06.04 (Mon), 05.04 (Sun), 04.04 (Sat) -> last workday is Fri 03.04
        // +1 extra workday buffer = Thu 02.04 -> 11 days before 13.04
        DateTimeOffset expiry = MakeUtc(2026, 4, 13);
        var config = new WorkdayAlertConfig(isEnabled: true, region: HolidayRegion.Pl, extraWorkdayBuffer: 1);

        int effective = HolidayCalendarProvider.EffectiveWarningThreshold(expiry, 7, config, TimeZoneInfo.Utc);
        Assert.Equal(11, effective);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void RegularWorkdayStart_DoesNotShift()
    {
        // 2026-06-17 (Wed) - 7 days = 2026-06-10 (Wed, regular working day in PL)
        DateTimeOffset expiry = MakeUtc(2026, 6, 17);
        var config = new WorkdayAlertConfig(isEnabled: true, region: HolidayRegion.Pl, extraWorkdayBuffer: 1);

        int effective = HolidayCalendarProvider.EffectiveWarningThreshold(expiry, 7, config, TimeZoneInfo.Utc);
        Assert.Equal(7, effective);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void HungaryPublicHolidays_MatchExpectedDates()
    {
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 3, 15), HolidayRegion.Hu, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 8, 20), HolidayRegion.Hu, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 10, 23), HolidayRegion.Hu, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 4, 3), HolidayRegion.Hu, TimeZoneInfo.Utc)); // Good Friday 2026
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 5, 25), HolidayRegion.Hu, TimeZoneInfo.Utc)); // Whit Monday 2026 (+50)
        Assert.False(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 12, 24), HolidayRegion.Hu, TimeZoneInfo.Utc));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void OtherSupportedCountries_SpotChecksAndObservedSubstituteRules()
    {
        // US: 2026-07-04 is Saturday -> observed on Friday 2026-07-03; Thanksgiving is 4th Thursday of Nov (2026-11-26)
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 7, 3), HolidayRegion.Us, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 11, 26), HolidayRegion.Us, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 1, 19), HolidayRegion.Us, TimeZoneInfo.Utc)); // MLK Jr. Day
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 5, 25), HolidayRegion.Us, TimeZoneInfo.Utc)); // Memorial Day

        // GB: Good Friday 2026-04-03; 2027-12-25 (Sat) & 2027-12-26 (Sun) -> substitute days Mon 2027-12-27 & Tue 2027-12-28
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 4, 3), HolidayRegion.Gb, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2027, 12, 27), HolidayRegion.Gb, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2027, 12, 28), HolidayRegion.Gb, TimeZoneInfo.Utc));

        // DE: Tag der Deutschen Einheit 2026-10-03, Ascension Day (+39 = 2026-05-14), Whit Monday (+50 = 2026-05-25)
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 10, 3), HolidayRegion.De, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 5, 14), HolidayRegion.De, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 5, 25), HolidayRegion.De, TimeZoneInfo.Utc));

        // CZ: Christmas Eve 2026-12-24 & Velvet Revolution 2026-11-17
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 12, 24), HolidayRegion.Cz, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 11, 17), HolidayRegion.Cz, TimeZoneInfo.Utc));

        // SK: SNP 2026-08-29 & Christmas Eve 2026-12-24
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 8, 29), HolidayRegion.Sk, TimeZoneInfo.Utc));
        Assert.True(HolidayCalendarProvider.IsPublicHoliday(MakeUtc(2026, 12, 24), HolidayRegion.Sk, TimeZoneInfo.Utc));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void AutoRegion_ResolvesKnownAndFallsBackToWeekendsOnly()
    {
        Assert.Equal(HolidayRegion.Pl, HolidayCalendarProvider.ResolvedRegion(HolidayRegion.Auto, CultureInfo.GetCultureInfo("pl-PL")));
        Assert.Equal(HolidayRegion.Hu, HolidayCalendarProvider.ResolvedRegion(HolidayRegion.Auto, CultureInfo.GetCultureInfo("hu-HU")));
        Assert.Equal(HolidayRegion.Gb, HolidayCalendarProvider.ResolvedRegion(HolidayRegion.Auto, CultureInfo.GetCultureInfo("en-GB")));
        Assert.Equal(HolidayRegion.WeekendsOnly, HolidayCalendarProvider.ResolvedRegion(HolidayRegion.Auto, CultureInfo.GetCultureInfo("ja-JP")));
    }

    [Fact]
    [Trait("Tier", "MockedIntegration")]
    public void NotificationsSeverityAndStateReducer_ShareSingleEffectiveWarningThresholdSourceOfTruth()
    {
        DateTimeOffset expiry = MakeUtc(2026, 12, 31, hour: 10);
        DateTimeOffset tuesdayDec22 = MakeUtc(2026, 12, 22, hour: 10);
        DateTimeOffset mondayDec21 = MakeUtc(2026, 12, 21, hour: 10);
        var config = new WorkdayAlertConfig(isEnabled: true, region: HolidayRegion.Pl, extraWorkdayBuffer: 1);
        var settings = AppSettings.Defaults with
        {
            WarningThresholdDays = 7,
            WorkdayShiftEnabled = true,
            WorkdayHolidayRegion = "pl",
            WorkdayExtraBuffer = 1
        };

        // 1. Notification threshold check
        Assert.True(NotificationDecisionEngine.IsWithinWarningThreshold(tuesdayDec22, expiry, 7, config, TimeZoneInfo.Utc));
        Assert.False(NotificationDecisionEngine.IsWithinWarningThreshold(mondayDec21, expiry, 7, config, TimeZoneInfo.Utc));

        NotificationDecisionResult dec22Decision = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            NotificationCheckReason.Automatic,
            expiry,
            settings,
            new NotificationPersistedState(),
            tuesdayDec22,
            IsAppWindowFocused: false,
            IsCriticalUpdateBlocking: false,
            TimeZone: TimeZoneInfo.Utc));
        Assert.True(dec22Decision.ShouldNotify);

        NotificationDecisionResult dec21Decision = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            NotificationCheckReason.Automatic,
            expiry,
            settings,
            new NotificationPersistedState(),
            mondayDec21,
            IsAppWindowFocused: false,
            IsCriticalUpdateBlocking: false,
            TimeZone: TimeZoneInfo.Utc));
        Assert.False(dec21Decision.ShouldNotify);
        Assert.Equal(NotificationSuppressionReason.AboveWarningThreshold, dec21Decision.SuppressionReason);

        // 2. PasswordExpirationMath.StatusSeverity
        Assert.Equal(PasswordStatusSeverity.Warning, PasswordExpirationMath.StatusSeverity(expiry, tuesdayDec22, 7, config, TimeZoneInfo.Utc));
        Assert.Equal(PasswordStatusSeverity.Healthy, PasswordExpirationMath.StatusSeverity(expiry, mondayDec21, 7, config, TimeZoneInfo.Utc));

        // 3. AppStateReducer (visual status / tray / dashboard)
        var snapshot = new PasswordStatusSnapshot(expiry.AddDays(-30), expiry, PasswordDataSource.Live, tuesdayDec22, true);
        AppSemanticState dec22UiState = AppStateReducer.Reduce(new AppStateInput(
            IdentityEnvironmentMode.ClassicAdDomain,
            false, true, snapshot, 7, UpdateBannerState.None, null, null, false,
            tuesdayDec22, TimeZoneInfo.Utc, config));
        Assert.Equal(AppStatusKind.Warning, dec22UiState.StatusKind);
        Assert.Equal(PasswordStatusSeverity.Warning, dec22UiState.EffectiveSeverity);

        AppSemanticState dec21UiState = AppStateReducer.Reduce(new AppStateInput(
            IdentityEnvironmentMode.ClassicAdDomain,
            false, true, snapshot, 7, UpdateBannerState.None, null, null, false,
            mondayDec21, TimeZoneInfo.Utc, config));
        Assert.Equal(AppStatusKind.Healthy, dec21UiState.StatusKind);
        Assert.Equal(PasswordStatusSeverity.Healthy, dec21UiState.EffectiveSeverity);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void AppSettings_SerializesWorkdayKeysMatchingMacOsContract()
    {
        string json = JsonSerializer.Serialize(AppSettings.Defaults);
        Assert.Contains("\"workday_shift_enabled\":true", json, StringComparison.Ordinal);
        Assert.Contains("\"workday_holiday_region\":\"auto\"", json, StringComparison.Ordinal);
        Assert.Contains("\"workday_extra_buffer\":1", json, StringComparison.Ordinal);
    }
}
