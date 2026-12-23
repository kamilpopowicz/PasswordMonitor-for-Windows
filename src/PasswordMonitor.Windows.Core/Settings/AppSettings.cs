using System.Text.Json.Serialization;
using PasswordMonitor.Windows.Core.Domain;

namespace PasswordMonitor.Windows.Core.Settings;

public sealed record AppSettings(
    int SchemaVersion = 1,
    int MaxPasswordAgeDays = 30,
    int WarningThresholdDays = 7,
    string NotificationTime = "09:00",
    string QuietHoursStart = "18:01",
    string QuietHoursEnd = "05:59",
    bool LaunchAtLogin = false,
    string AppLanguage = "system",
    string ThemeMode = "auto",
    bool MinimalLogging = true,
    bool AutomaticUpdateChecks = true,
    [property: JsonPropertyName(WorkdayAlertConfig.EnabledKey)] bool WorkdayShiftEnabled = WorkdayAlertConfig.DefaultEnabled,
    [property: JsonPropertyName(WorkdayAlertConfig.RegionKey)] string WorkdayHolidayRegion = "auto",
    [property: JsonPropertyName(WorkdayAlertConfig.ExtraBufferKey)] int WorkdayExtraBuffer = WorkdayAlertConfig.DefaultExtraWorkdayBuffer,
    [property: JsonPropertyName("advanced_mode_enabled")] bool AdvancedModeEnabled = false)
{
    public static AppSettings Defaults { get; } = new();

    public WorkdayAlertConfig ToWorkdayAlertConfig()
    {
        HolidayRegion parsedRegion = HolidayCalendarProvider.TryParseRegion(WorkdayHolidayRegion, out HolidayRegion r)
            ? r
            : WorkdayAlertConfig.DefaultRegion;

        return new WorkdayAlertConfig(
            isEnabled: WorkdayShiftEnabled,
            region: parsedRegion,
            extraWorkdayBuffer: WorkdayExtraBuffer);
    }
}

public interface ISettingsStore
{
    AppSettings Load();
    void Save(AppSettings settings);
    void Delete();
}
