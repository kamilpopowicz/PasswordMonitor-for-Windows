using System.Runtime.Versioning;
using System.Text.Json;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Storage;
using PasswordMonitor.Windows.Platform.Security;

namespace PasswordMonitor.Windows.Platform.Storage;

[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class PerUserFilePasswordStatusCache : IPasswordStatusCache
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _cacheDirectory;
    private readonly string _cacheFilePath;
    private readonly ILogService? _logger;

    public PerUserFilePasswordStatusCache(string? cacheDirectory = null, ILogService? logger = null)
    {
        _cacheDirectory = string.IsNullOrWhiteSpace(cacheDirectory)
            ? Path.Combine(UserAclHelper.GetPerUserAppDataRoot(), "Cache")
            : cacheDirectory;
        _cacheFilePath = Path.Combine(_cacheDirectory, "password-status-cache.json");
        _logger = logger;
    }

    public async Task<CachedPasswordStatus?> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_cacheFilePath))
        {
            return null;
        }

        try
        {
            UserAclHelper.RejectReparsePoint(_cacheDirectory);
            UserAclHelper.RejectReparsePoint(_cacheFilePath);

            string json = await File.ReadAllTextAsync(_cacheFilePath, cancellationToken).ConfigureAwait(false);
            CachedPasswordStatus? cached = JsonSerializer.Deserialize<CachedPasswordStatus>(json, SerializerOptions);
            if (cached is null || cached.SchemaVersion != CurrentSchemaVersion)
            {
                QuarantineCorruptedCache();
                return null;
            }

            return cached;
        }
        catch (JsonException)
        {
            QuarantineCorruptedCache();
            return null;
        }
        catch (IOException)
        {
            _logger?.Log(LogSeverity.Warning, "Cache", "Could not read offline cache file.", DiagnosticCode.CacheCorrupted);
            return null;
        }
    }

    public async Task SaveAsync(CachedPasswordStatus status, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(status);

        UserAclHelper.EnsureOwnerOnlyDirectory(_cacheDirectory);
        string tempPath = Path.Combine(_cacheDirectory, $"cache-{Guid.NewGuid():N}.tmp");

        CachedPasswordStatus normalized = status with { SchemaVersion = CurrentSchemaVersion };
        string json = JsonSerializer.Serialize(normalized, SerializerOptions);

        await File.WriteAllTextAsync(tempPath, json, cancellationToken).ConfigureAwait(false);
        UserAclHelper.ApplyOwnerOnlyFileAcl(tempPath);

        if (File.Exists(_cacheFilePath))
        {
            UserAclHelper.RejectReparsePoint(_cacheFilePath);
        }

        File.Move(tempPath, _cacheFilePath, overwrite: true);
        UserAclHelper.ApplyOwnerOnlyFileAcl(_cacheFilePath);
    }

    public Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(_cacheFilePath))
        {
            UserAclHelper.RejectReparsePoint(_cacheFilePath);
            File.Delete(_cacheFilePath);
        }

        return Task.CompletedTask;
    }

    private void QuarantineCorruptedCache()
    {
        _logger?.Log(LogSeverity.Warning, "Cache", "Corrupted or incompatible offline cache detected; resetting cache.", DiagnosticCode.CacheCorrupted);
        try
        {
            if (File.Exists(_cacheFilePath))
            {
                File.Delete(_cacheFilePath);
            }
        }
        catch (IOException)
        {
            // Ignore cleanup failure; next live save will overwrite atomically.
        }
    }
}
