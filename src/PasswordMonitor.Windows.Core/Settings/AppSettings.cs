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
    bool AutomaticUpdateChecks = true)
{
    public static AppSettings Defaults { get; } = new();
}

public interface ISettingsStore
{
    AppSettings Load();
    void Save(AppSettings settings);
    void Delete();
}
