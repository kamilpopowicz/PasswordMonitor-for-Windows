using System.Globalization;
using PasswordMonitor.Windows.Core.Domain;

namespace PasswordMonitor.Windows.Core.Settings;

public sealed record SettingsValidationResult(
    AppSettings Normalized,
    IReadOnlyList<string> ValidationErrors)
{
    public bool IsValid => ValidationErrors.Count == 0;
}

public static class SettingsValidator
{
    public const int MinPasswordAgeDays = 1;
    public const int MaxPasswordAgeDaysLimit = 3650;

    public static SettingsValidationResult ValidateAndNormalize(AppSettings? candidate)
    {
        AppSettings input = candidate ?? AppSettings.Defaults;
        var errors = new List<string>();

        int maxAge = input.MaxPasswordAgeDays;
        if (maxAge < MinPasswordAgeDays || maxAge > MaxPasswordAgeDaysLimit)
        {
            errors.Add("MaxPasswordAgeDaysOutOfRange");
            maxAge = Math.Clamp(maxAge, MinPasswordAgeDays, MaxPasswordAgeDaysLimit);
        }

        int warning = input.WarningThresholdDays;
        if (warning < 1 || warning > maxAge)
        {
            errors.Add("WarningThresholdOutOfRange");
            warning = Math.Clamp(warning, 1, maxAge);
        }

        string notificationTime = NormalizeTime(input.NotificationTime, AppSettings.Defaults.NotificationTime, "NotificationTimeInvalid", errors);
        string quietStart = NormalizeTime(input.QuietHoursStart, AppSettings.Defaults.QuietHoursStart, "QuietHoursStartInvalid", errors);
        string quietEnd = NormalizeTime(input.QuietHoursEnd, AppSettings.Defaults.QuietHoursEnd, "QuietHoursEndInvalid", errors);

        string language = input.AppLanguage?.Trim().ToLowerInvariant() switch
        {
            "en" or "en-us" => "en-US",
            "pl" or "pl-pl" => "pl-PL",
            "system" or "" or null => "system",
            _ => "system"
        };

        string theme = input.ThemeMode?.Trim().ToLowerInvariant() switch
        {
            "light" => "light",
            "dark" => "dark",
            _ => "auto"
        };

        string normalizedHolidayRegion;
        if (HolidayCalendarProvider.TryParseRegion(input.WorkdayHolidayRegion, out HolidayRegion parsedRegion))
        {
            normalizedHolidayRegion = HolidayCalendarProvider.ToConfigValue(parsedRegion);
        }
        else
        {
            errors.Add("WorkdayHolidayRegionInvalid");
            normalizedHolidayRegion = HolidayCalendarProvider.ToConfigValue(WorkdayAlertConfig.DefaultRegion);
        }

        int workdayBuffer = input.WorkdayExtraBuffer;
        if (workdayBuffer < WorkdayAlertConfig.MinExtraWorkdayBuffer
            || workdayBuffer > WorkdayAlertConfig.MaxExtraWorkdayBuffer)
        {
            errors.Add("WorkdayExtraBufferOutOfRange");
            workdayBuffer = Math.Clamp(
                workdayBuffer,
                WorkdayAlertConfig.MinExtraWorkdayBuffer,
                WorkdayAlertConfig.MaxExtraWorkdayBuffer);
        }

        var normalized = new AppSettings(
            SchemaVersion: 1,
            MaxPasswordAgeDays: maxAge,
            WarningThresholdDays: warning,
            NotificationTime: notificationTime,
            QuietHoursStart: quietStart,
            QuietHoursEnd: quietEnd,
            LaunchAtLogin: input.LaunchAtLogin,
            AppLanguage: language,
            ThemeMode: theme,
            MinimalLogging: input.MinimalLogging,
            AutomaticUpdateChecks: input.AutomaticUpdateChecks,
            WorkdayShiftEnabled: input.WorkdayShiftEnabled,
            WorkdayHolidayRegion: normalizedHolidayRegion,
            WorkdayExtraBuffer: workdayBuffer,
            AdvancedModeEnabled: input.AdvancedModeEnabled);

        return new SettingsValidationResult(normalized, errors);
    }

    public static bool TryParseHourMinute(string? raw, out TimeOnly time)
    {
        return TimeOnly.TryParseExact(
            raw?.Trim(),
            "HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time);
    }

    public static IReadOnlyList<string> ComputeChangedKeys(AppSettings previous, AppSettings updated)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(updated);

        var changed = new List<string>();
        if (previous.MaxPasswordAgeDays != updated.MaxPasswordAgeDays) changed.Add(nameof(AppSettings.MaxPasswordAgeDays));
        if (previous.WarningThresholdDays != updated.WarningThresholdDays) changed.Add(nameof(AppSettings.WarningThresholdDays));
        if (!string.Equals(previous.NotificationTime, updated.NotificationTime, StringComparison.Ordinal)) changed.Add(nameof(AppSettings.NotificationTime));
        if (!string.Equals(previous.QuietHoursStart, updated.QuietHoursStart, StringComparison.Ordinal)) changed.Add(nameof(AppSettings.QuietHoursStart));
        if (!string.Equals(previous.QuietHoursEnd, updated.QuietHoursEnd, StringComparison.Ordinal)) changed.Add(nameof(AppSettings.QuietHoursEnd));
        if (previous.LaunchAtLogin != updated.LaunchAtLogin) changed.Add(nameof(AppSettings.LaunchAtLogin));
        if (!string.Equals(previous.AppLanguage, updated.AppLanguage, StringComparison.OrdinalIgnoreCase)) changed.Add(nameof(AppSettings.AppLanguage));
        if (!string.Equals(previous.ThemeMode, updated.ThemeMode, StringComparison.OrdinalIgnoreCase)) changed.Add(nameof(AppSettings.ThemeMode));
        if (previous.MinimalLogging != updated.MinimalLogging) changed.Add(nameof(AppSettings.MinimalLogging));
        if (previous.AutomaticUpdateChecks != updated.AutomaticUpdateChecks) changed.Add(nameof(AppSettings.AutomaticUpdateChecks));
        if (previous.WorkdayShiftEnabled != updated.WorkdayShiftEnabled) changed.Add(WorkdayAlertConfig.EnabledKey);
        if (!string.Equals(previous.WorkdayHolidayRegion, updated.WorkdayHolidayRegion, StringComparison.OrdinalIgnoreCase)) changed.Add(WorkdayAlertConfig.RegionKey);
        if (previous.WorkdayExtraBuffer != updated.WorkdayExtraBuffer) changed.Add(WorkdayAlertConfig.ExtraBufferKey);
        if (previous.AdvancedModeEnabled != updated.AdvancedModeEnabled) changed.Add("advanced_mode_enabled");
        return changed;
    }

    private static string NormalizeTime(string? value, string fallback, string errorCode, List<string> errors)
    {
        if (TryParseHourMinute(value, out TimeOnly parsed))
        {
            return parsed.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        errors.Add(errorCode);
        return fallback;
    }
}
