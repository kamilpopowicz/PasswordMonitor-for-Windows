using System.Runtime.Versioning;
using PasswordMonitor.Windows.Platform.Security;
using PasswordMonitor.Windows.Platform.Startup;

namespace PasswordMonitor.Windows.Platform.Maintenance;

/// <summary>
/// Safely removes all app-owned local data (settings, cache, state, active/rotated logs)
/// and disables per-user startup registration without ever touching Windows Credential Manager.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class LocalDataCleanupService
{
    private readonly string _appDataRoot;
    private readonly IStartupRegistrationService? _startupRegistration;

    public LocalDataCleanupService(
        string? appDataRoot = null,
        IStartupRegistrationService? startupRegistration = null)
    {
        _appDataRoot = Path.GetFullPath(
            string.IsNullOrWhiteSpace(appDataRoot)
                ? UserAclHelper.GetPerUserAppDataRoot()
                : appDataRoot);
        _startupRegistration = startupRegistration;
    }

    public static bool IsSafeAppOwnedSubpath(string rootPath, string candidatePath)
    {
        string normalizedRoot = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        string normalizedCandidate = Path.GetFullPath(candidatePath);
        return normalizedCandidate.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    public void DeleteAllLocalAppData(bool disableStartup = true)
    {
        if (disableStartup)
        {
            _startupRegistration?.SetEnabled(false);
        }

        if (!System.IO.Directory.Exists(_appDataRoot))
        {
            return;
        }

        UserAclHelper.RejectReparsePoint(_appDataRoot);

        string[] ownedSubdirs = ["Cache", "Logs", "Settings", "State"];
        foreach (string subdir in ownedSubdirs)
        {
            string fullPath = Path.Combine(_appDataRoot, subdir);
            if (!IsSafeAppOwnedSubpath(_appDataRoot, fullPath))
            {
                throw new UnauthorizedAccessException("Refusing to delete path outside PasswordMonitor app data root.");
            }

            if (System.IO.Directory.Exists(fullPath))
            {
                UserAclHelper.RejectReparsePoint(fullPath);
                System.IO.Directory.Delete(fullPath, recursive: true);
            }
        }
    }
}
