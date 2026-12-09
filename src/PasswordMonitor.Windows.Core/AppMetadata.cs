namespace PasswordMonitor.Windows.Core;

public enum ReleaseChannel
{
    PreProduction,
    Stable
}

public static class AppMetadata
{
    public const string ProductName = "PasswordMonitor for Windows";
    public const string ManifestDomainPrefix = "PasswordMonitorForWindowsUpdateManifest/v1";

    public static ReleaseChannel DetermineChannel(string semVer)
    {
        if (string.IsNullOrWhiteSpace(semVer))
        {
            return ReleaseChannel.PreProduction;
        }

        string normalized = semVer.Trim();
        if (normalized.StartsWith('v') || normalized.StartsWith('V'))
        {
            normalized = normalized[1..];
        }

        if (normalized.Contains('-', StringComparison.Ordinal))
        {
            return ReleaseChannel.PreProduction;
        }

        string[] parts = normalized.Split('.');
        if (parts.Length < 3 || !int.TryParse(parts[0], out int major))
        {
            return ReleaseChannel.PreProduction;
        }

        return major >= 1 ? ReleaseChannel.Stable : ReleaseChannel.PreProduction;
    }
}
