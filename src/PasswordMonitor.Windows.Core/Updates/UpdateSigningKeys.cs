namespace PasswordMonitor.Windows.Core.Updates;

/// <summary>
/// Pinned Ed25519 public keys and repository metadata for verifying GitHub Release update manifests.
/// Private keys live exclusively in the protected GitHub release-signing environment.
/// </summary>
public static class UpdateSigningKeys
{
    public const string DefaultRepositorySlug = "kamilpopowicz/PasswordMonitor-for-Windows";
    public const string DefaultAssetName = "PasswordMonitorForWindows-x64.zip";
    public const string DefaultPackageIdentityName = "KamilPopowicz.PasswordMonitorForWindows";
    public const string DefaultPublisherSubject = "CN=Kamil Popowicz";
    public const string ActiveSigningKeyId = "passwordmonitor-windows-2026-12";
    public const string ActivePublicKeyBase64 = "9ujJIImd9+Q+JS4xJXOGYm0JSSZKGzYDE5cz1nV1IyY=";

    public static IReadOnlyDictionary<string, byte[]> PinnedPublicKeys { get; } =
        new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [ActiveSigningKeyId] = Convert.FromBase64String(ActivePublicKeyBase64)
        };

    public static ManifestVerificationContext CreateVerificationContext(
        string installedVersion,
        Version? currentWindowsVersion = null)
    {
        bool allowPreReleases = SemVer.TryParse(installedVersion, out SemVer parsed) && parsed.IsPreRelease;
        return new ManifestVerificationContext(
            InstalledVersion: installedVersion,
            ExpectedReleaseTag: string.Empty,
            ExpectedAssetName: DefaultAssetName,
            ExpectedPackageIdentityName: DefaultPackageIdentityName,
            ExpectedPublisherSubject: DefaultPublisherSubject,
            CurrentWindowsVersion: currentWindowsVersion ?? Environment.OSVersion.Version,
            PinnedEd25519PublicKeys: PinnedPublicKeys,
            AllowPreReleases: allowPreReleases);
    }
}
