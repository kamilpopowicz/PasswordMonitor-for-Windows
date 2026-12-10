using System.Runtime.Versioning;
using System.Text.Json;
using PasswordMonitor.Windows.Core.Settings;
using PasswordMonitor.Windows.Platform.Security;

namespace PasswordMonitor.Windows.Platform.Settings;

[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class PerUserSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _settingsDirectory;
    private readonly string _settingsFilePath;

    public PerUserSettingsStore(string? settingsDirectory = null)
    {
        _settingsDirectory = string.IsNullOrWhiteSpace(settingsDirectory)
            ? Path.Combine(UserAclHelper.GetPerUserAppDataRoot(), "Settings")
            : settingsDirectory;
        _settingsFilePath = Path.Combine(_settingsDirectory, "settings.json");
    }

    public AppSettings Load()
    {
        if (!File.Exists(_settingsFilePath))
        {
            return AppSettings.Defaults;
        }

        try
        {
            UserAclHelper.RejectReparsePoint(_settingsDirectory);
            UserAclHelper.RejectReparsePoint(_settingsFilePath);
            string json = File.ReadAllText(_settingsFilePath);
            AppSettings? parsed = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            return SettingsValidator.ValidateAndNormalize(parsed).Normalized;
        }
        catch (JsonException)
        {
            return AppSettings.Defaults;
        }
        catch (IOException)
        {
            return AppSettings.Defaults;
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        AppSettings normalized = SettingsValidator.ValidateAndNormalize(settings).Normalized;
        UserAclHelper.EnsureOwnerOnlyDirectory(_settingsDirectory);

        string tempPath = Path.Combine(_settingsDirectory, $"settings-{Guid.NewGuid():N}.tmp");
        string json = JsonSerializer.Serialize(normalized, SerializerOptions);
        File.WriteAllText(tempPath, json);
        UserAclHelper.ApplyOwnerOnlyFileAcl(tempPath);

        if (File.Exists(_settingsFilePath))
        {
            UserAclHelper.RejectReparsePoint(_settingsFilePath);
        }

        File.Move(tempPath, _settingsFilePath, overwrite: true);
        UserAclHelper.ApplyOwnerOnlyFileAcl(_settingsFilePath);
    }

    public void Delete()
    {
        if (File.Exists(_settingsFilePath))
        {
            UserAclHelper.RejectReparsePoint(_settingsFilePath);
            File.Delete(_settingsFilePath);
        }
    }
}
