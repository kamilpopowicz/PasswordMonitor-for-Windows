using System.Runtime.Versioning;

namespace PasswordMonitor.Windows.Platform;

[SupportedOSPlatform("windows10.0.19041.0")]
public static class PlatformEnvironment
{
    public static string PlatformName => "Windows";
}
