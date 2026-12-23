using PasswordMonitor.Windows.Core.Settings;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Settings;

public sealed class SettingsValidatorTests
{
    [Fact]
    [Trait("Tier", "Unit")]
    public void ValidateAndNormalize_ClampsInvalidRangesAndFixesMalformedTimes()
    {
        var invalid = new AppSettings(
            MaxPasswordAgeDays: 0,
            WarningThresholdDays: 99,
            NotificationTime: "99:99",
            QuietHoursStart: "bad",
            QuietHoursEnd: "05:59",
            AppLanguage: "PL",
            ThemeMode: "DARK");

        SettingsValidationResult result = SettingsValidator.ValidateAndNormalize(invalid);

        Assert.False(result.IsValid);
        Assert.Equal(1, result.Normalized.MaxPasswordAgeDays);
        Assert.Equal(1, result.Normalized.WarningThresholdDays);
        Assert.Equal("09:00", result.Normalized.NotificationTime);
        Assert.Equal("18:01", result.Normalized.QuietHoursStart);
        Assert.Equal("pl-PL", result.Normalized.AppLanguage);
        Assert.Equal("dark", result.Normalized.ThemeMode);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void ComputeChangedKeys_EmitsOnlyModifiedFields()
    {
        AppSettings initial = AppSettings.Defaults;
        AppSettings updated = initial with
        {
            WarningThresholdDays = 10,
            ThemeMode = "dark"
        };

        IReadOnlyList<string> diff = SettingsValidator.ComputeChangedKeys(initial, updated);
        Assert.Equal(["WarningThresholdDays", "ThemeMode"], diff);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void ValidateAndNormalize_ClampsWorkdayBufferAndValidatesHolidayRegion()
    {
        var invalid = AppSettings.Defaults with
        {
            WorkdayHolidayRegion = "mars",
            WorkdayExtraBuffer = 99
        };

        SettingsValidationResult result = SettingsValidator.ValidateAndNormalize(invalid);
        Assert.False(result.IsValid);
        Assert.Equal("auto", result.Normalized.WorkdayHolidayRegion);
        Assert.Equal(5, result.Normalized.WorkdayExtraBuffer);

        var updated = AppSettings.Defaults with
        {
            WorkdayShiftEnabled = false,
            WorkdayHolidayRegion = "pl",
            WorkdayExtraBuffer = 2
        };
        IReadOnlyList<string> diff = SettingsValidator.ComputeChangedKeys(AppSettings.Defaults, updated);
        Assert.Contains("workday_shift_enabled", diff);
        Assert.Contains("workday_holiday_region", diff);
        Assert.Contains("workday_extra_buffer", diff);

        Assert.False(AppSettings.Defaults.AdvancedModeEnabled);
        IReadOnlyList<string> advDiff = SettingsValidator.ComputeChangedKeys(
            AppSettings.Defaults,
            AppSettings.Defaults with { AdvancedModeEnabled = true });
        Assert.Contains("advanced_mode_enabled", advDiff);
    }
}
