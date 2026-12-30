using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using PasswordMonitor.Windows.Core.Maintenance;
using PasswordMonitor.Windows.Platform.Security;
using PasswordMonitor.Windows.Platform.Startup;

namespace PasswordMonitor.Windows.Platform.Maintenance;

/// <summary>
/// Safely removes all app-owned local data (settings, cache, state, active/rotated logs),
/// disables per-user startup registration, removes Start Menu / Add-Remove Programs entries,
/// and optionally schedules removal of the per-user install folder without ever touching Windows Credential Manager.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class LocalDataCleanupService
{
    private static readonly nint HkeyCurrentUser = new(unchecked((int)0x80000001));
    private const string UninstallSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PasswordMonitor";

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
        => UninstallPathGuard.IsSafeAppOwnedSubpath(rootPath, candidatePath);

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

    /// <summary>
    /// Full macOS-parity per-user uninstall triggered from Settings -> Advanced:
    /// disables startup, removes local data, Start Menu shortcut, HKCU Uninstall registry entry,
    /// and schedules delayed removal of the dedicated per-user install folder (%LOCALAPPDATA%\Programs\PasswordMonitor).
    /// Caller should immediately exit the process after invoking this method.
    /// </summary>
    public void DeleteAppAndData(string? currentExecutablePath = null)
    {
        DeleteAllLocalAppData(disableStartup: true);
        TryDeleteEmptyAppDataRoot();
        RemoveStartMenuShortcut();
        RemoveAddRemoveProgramsEntry();
        ScheduleInstallDirectoryRemoval(currentExecutablePath);
    }

    private void TryDeleteEmptyAppDataRoot()
    {
        try
        {
            if (System.IO.Directory.Exists(_appDataRoot)
                && !System.IO.Directory.EnumerateFileSystemEntries(_appDataRoot).Any())
            {
                UserAclHelper.RejectReparsePoint(_appDataRoot);
                System.IO.Directory.Delete(_appDataRoot, recursive: false);
            }
        }
        catch (IOException)
        {
            // Ignore if log handle is still open until process exits.
        }
    }

    private static void RemoveStartMenuShortcut()
    {
        try
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string shortcutPath = Path.Combine(appData, "Microsoft", "Windows", "Start Menu", "Programs", "PasswordMonitor.lnk");
            if (File.Exists(shortcutPath))
            {
                File.Delete(shortcutPath);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup.
        }
        catch (UnauthorizedAccessException)
        {
            // Best-effort cleanup.
        }
    }

    private static void RemoveAddRemoveProgramsEntry()
    {
        _ = RegDeleteKeyW(HkeyCurrentUser, UninstallSubKeyPath);
    }

    private static void ScheduleInstallDirectoryRemoval(string? currentExecutablePath)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            return;
        }

        string expectedProgramsRoot = Path.Combine(localAppData, "Programs");
        string standardInstallDir = Path.Combine(expectedProgramsRoot, "PasswordMonitor");

        string? candidateDir = !string.IsNullOrWhiteSpace(currentExecutablePath)
            ? Path.GetDirectoryName(currentExecutablePath)
            : standardInstallDir;

        string? targetDir = null;
        if (UninstallPathGuard.IsSafeUninstallInstallDirectory(candidateDir, expectedProgramsRoot)
            && System.IO.Directory.Exists(candidateDir))
        {
            targetDir = Path.GetFullPath(candidateDir);
        }
        else if (UninstallPathGuard.IsSafeUninstallInstallDirectory(standardInstallDir, expectedProgramsRoot)
            && System.IO.Directory.Exists(standardInstallDir))
        {
            targetDir = Path.GetFullPath(standardInstallDir);
        }

        if (targetDir is null)
        {
            return;
        }

        UserAclHelper.RejectReparsePoint(targetDir);

        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"{targetDir}\"",
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        _ = Process.Start(startInfo);
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegDeleteKeyW(nint hKey, string lpSubKey);
}
