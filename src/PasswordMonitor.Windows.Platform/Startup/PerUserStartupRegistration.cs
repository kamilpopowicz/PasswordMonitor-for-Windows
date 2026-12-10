using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace PasswordMonitor.Windows.Platform.Startup;

public interface IStartupRegistrationService
{
    bool IsEnabled();
    void SetEnabled(bool enabled, string? executablePath = null);
}

/// <summary>
/// Per-user Windows startup registration using HKCU Run key (standard user, zero admin rights required).
/// Replaced by MSIX StartupTask when running in packaged MSIX identity mode.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class PerUserStartupRegistration : IStartupRegistrationService
{
    private const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "PasswordMonitorForWindows";
    private static readonly nint HkeyCurrentUser = new(unchecked((int)0x80000001));
    private const uint KeyQueryValue = 0x0001;
    private const uint KeySetValue = 0x0002;
    private const uint RegSz = 1;

    public bool IsEnabled()
    {
        int openResult = RegOpenKeyExW(HkeyCurrentUser, RunSubKeyPath, 0, KeyQueryValue, out nint hKey);
        if (openResult != 0)
        {
            return false;
        }

        try
        {
            uint dataSize = 0;
            int queryResult = RegQueryValueExW(hKey, ValueName, nint.Zero, out uint type, nint.Zero, ref dataSize);
            return queryResult == 0 && type == RegSz && dataSize > 2;
        }
        finally
        {
            _ = RegCloseKey(hKey);
        }
    }

    public void SetEnabled(bool enabled, string? executablePath = null)
    {
        int openResult = RegOpenKeyExW(HkeyCurrentUser, RunSubKeyPath, 0, KeySetValue, out nint hKey);
        if (openResult != 0)
        {
            return;
        }

        try
        {
            if (!enabled)
            {
                _ = RegDeleteValueW(hKey, ValueName);
                return;
            }

            string targetExe = string.IsNullOrWhiteSpace(executablePath)
                ? (Environment.ProcessPath ?? string.Empty)
                : executablePath;

            if (string.IsNullOrWhiteSpace(targetExe))
            {
                return;
            }

            string command = $"\"{targetExe}\" --background";
            byte[] bytes = Encoding.Unicode.GetBytes(command + '\0');
            _ = RegSetValueExW(hKey, ValueName, 0, RegSz, bytes, (uint)bytes.Length);
        }
        finally
        {
            _ = RegCloseKey(hKey);
        }
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegOpenKeyExW(nint hKey, string lpSubKey, uint ulOptions, uint samDesired, out nint phkResult);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegQueryValueExW(nint hKey, string lpValueName, nint lpReserved, out uint lpType, nint lpData, ref uint lpcbData);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegSetValueExW(nint hKey, string lpValueName, uint reserved, uint dwType, byte[] lpData, uint cbData);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegDeleteValueW(nint hKey, string lpValueName);

    [DllImport("advapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegCloseKey(nint hKey);
}
