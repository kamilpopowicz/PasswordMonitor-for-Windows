using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using PasswordMonitor.Windows.Core.Diagnostics;

namespace PasswordMonitor.Windows.Core.Updates;

public readonly record struct SemVer(int Major, int Minor, int Patch, string? PreRelease = null) : IComparable<SemVer>
{
    public bool IsPreRelease => !string.IsNullOrWhiteSpace(PreRelease);

    public static bool TryParse(string? raw, out SemVer version)
    {
        version = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string trimmed = raw.Trim();
        if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
        {
            trimmed = trimmed[1..];
        }

        string? pre = null;
        int dashIndex = trimmed.IndexOf('-', StringComparison.Ordinal);
        if (dashIndex >= 0)
        {
            pre = trimmed[(dashIndex + 1)..];
            trimmed = trimmed[..dashIndex];
            if (string.IsNullOrWhiteSpace(pre))
            {
                return false;
            }
        }

        string[] parts = trimmed.Split('.');
        if (parts.Length != 3
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int patch))
        {
            return false;
        }

        version = new SemVer(major, minor, patch, pre);
        return true;
    }

    public int CompareTo(SemVer other)
    {
        int cmp = Major.CompareTo(other.Major);
        if (cmp != 0) return cmp;
        cmp = Minor.CompareTo(other.Minor);
        if (cmp != 0) return cmp;
        cmp = Patch.CompareTo(other.Patch);
        if (cmp != 0) return cmp;

        if (!IsPreRelease && other.IsPreRelease) return 1;
        if (IsPreRelease && !other.IsPreRelease) return -1;
        return string.Compare(PreRelease, other.PreRelease, StringComparison.Ordinal);
    }

    public override string ToString() => IsPreRelease ? $"{Major}.{Minor}.{Patch}-{PreRelease}" : $"{Major}.{Minor}.{Patch}";
}

public sealed record WindowsUpdateManifest(
    [property: JsonPropertyName("manifestVersion")] int ManifestVersion,
    [property: JsonPropertyName("platform")] string Platform,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("tag")] string Tag,
    [property: JsonPropertyName("assetName")] string AssetName,
    [property: JsonPropertyName("assetSHA256")] string AssetSha256,
    [property: JsonPropertyName("installerType")] string InstallerType,
    [property: JsonPropertyName("packageIdentityName")] string PackageIdentityName,
    [property: JsonPropertyName("publisherSubject")] string PublisherSubject,
    [property: JsonPropertyName("minimumWindowsVersion")] string MinimumWindowsVersion,
    [property: JsonPropertyName("signingKeyID")] string SigningKeyId,
    [property: JsonPropertyName("urgency")] string Urgency,
    [property: JsonPropertyName("releaseNotesURL")] string ReleaseNotesUrl);

public sealed record SignedUpdateManifestEnvelope(
    [property: JsonPropertyName("manifest")] WindowsUpdateManifest Manifest,
    [property: JsonPropertyName("signature")] string Signature);

public sealed record ManifestVerificationContext(
    string InstalledVersion,
    string ExpectedReleaseTag,
    string ExpectedAssetName,
    string ExpectedPackageIdentityName,
    string ExpectedPublisherSubject,
    Version CurrentWindowsVersion,
    IReadOnlyDictionary<string, byte[]> PinnedEd25519PublicKeys,
    bool AllowPreReleases = false);

public sealed record ManifestVerificationResult(
    bool IsValid,
    UpdateUrgency? Urgency,
    string? DiagnosticCode,
    string? FailureReason);

public static class UpdateManifestVerifier
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "github.com",
        "api.github.com",
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com"
    };

    public static bool IsAllowedDownloadUri(Uri? uri)
    {
        if (uri is null || !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return AllowedHosts.Contains(uri.Host);
    }

    public static byte[] BuildCanonicalSigningPayload(WindowsUpdateManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        // Canonical alphabetically-sorted JSON object of all manifest fields
        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["assetName"] = manifest.AssetName,
            ["assetSHA256"] = manifest.AssetSha256,
            ["installerType"] = manifest.InstallerType,
            ["manifestVersion"] = manifest.ManifestVersion,
            ["minimumWindowsVersion"] = manifest.MinimumWindowsVersion,
            ["packageIdentityName"] = manifest.PackageIdentityName,
            ["platform"] = manifest.Platform,
            ["publisherSubject"] = manifest.PublisherSubject,
            ["releaseNotesURL"] = manifest.ReleaseNotesUrl,
            ["signingKeyID"] = manifest.SigningKeyId,
            ["tag"] = manifest.Tag,
            ["urgency"] = manifest.Urgency,
            ["version"] = manifest.Version
        };

        string canonicalJson = JsonSerializer.Serialize(sorted);
        string payload = $"{AppMetadata.ManifestDomainPrefix}\n{canonicalJson}";
        return Encoding.UTF8.GetBytes(payload);
    }

    public static string SignManifest(WindowsUpdateManifest manifest, byte[] ed25519PrivateKey32Bytes)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(ed25519PrivateKey32Bytes);

        byte[] payload = BuildCanonicalSigningPayload(manifest);
        var signer = new Ed25519Signer();
        signer.Init(forSigning: true, new Ed25519PrivateKeyParameters(ed25519PrivateKey32Bytes, 0));
        signer.BlockUpdate(payload, 0, payload.Length);
        return Convert.ToBase64String(signer.GenerateSignature());
    }

    public static ManifestVerificationResult VerifyEnvelope(
        SignedUpdateManifestEnvelope? envelope,
        ManifestVerificationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (envelope?.Manifest is null || string.IsNullOrWhiteSpace(envelope.Signature))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Missing manifest or signature.");
        }

        WindowsUpdateManifest m = envelope.Manifest;

        if (m.ManifestVersion != 1)
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Unsupported manifest version.");
        }

        if (!string.Equals(m.Platform, "windows", StringComparison.Ordinal))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Manifest platform mismatch.");
        }

        if (!SemVer.TryParse(context.InstalledVersion, out SemVer installedVer)
            || !SemVer.TryParse(m.Version, out SemVer remoteVer)
            || !SemVer.TryParse(context.ExpectedReleaseTag, out SemVer tagVer))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Invalid SemVer format.");
        }

        if (!context.AllowPreReleases && remoteVer.IsPreRelease)
        {
            return Fail(DiagnosticCode.UpdateDowngradeRejected, "Pre-release ignored on stable channel.");
        }

        if (remoteVer.CompareTo(installedVer) <= 0)
        {
            return Fail(DiagnosticCode.UpdateDowngradeRejected, "Remote version is not newer than installed version.");
        }

        if (!string.Equals(m.Tag, context.ExpectedReleaseTag, StringComparison.Ordinal)
            || !string.Equals(m.Tag, $"v{m.Version}", StringComparison.Ordinal)
            || remoteVer.CompareTo(tagVer) != 0)
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Manifest tag/version mismatch.");
        }

        if (!string.Equals(m.AssetName, context.ExpectedAssetName, StringComparison.Ordinal))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Unexpected asset name.");
        }

        if (string.IsNullOrWhiteSpace(m.AssetSha256) || m.AssetSha256.Length != 64 || !IsLowerHex(m.AssetSha256))
        {
            return Fail(DiagnosticCode.UpdateHashMismatch, "Invalid SHA-256 format in manifest.");
        }

        if (!string.Equals(m.PackageIdentityName, context.ExpectedPackageIdentityName, StringComparison.Ordinal))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Package identity mismatch.");
        }

        if (!string.Equals(m.PublisherSubject, context.ExpectedPublisherSubject, StringComparison.Ordinal))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Publisher subject mismatch.");
        }

        if (!Version.TryParse(m.MinimumWindowsVersion, out Version? minWin) || context.CurrentWindowsVersion < minWin)
        {
            return Fail(DiagnosticCode.UpdateInstallFailed, "Current Windows build does not meet minimumWindowsVersion.");
        }

        UpdateUrgency urgency;
        if (string.Equals(m.Urgency, "normal", StringComparison.Ordinal))
        {
            urgency = UpdateUrgency.Normal;
        }
        else if (string.Equals(m.Urgency, "critical", StringComparison.Ordinal))
        {
            urgency = UpdateUrgency.Critical;
        }
        else
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Unknown urgency value.");
        }

        if (!Uri.TryCreate(m.ReleaseNotesUrl, UriKind.Absolute, out Uri? notesUri) || !IsAllowedDownloadUri(notesUri))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Untrusted releaseNotesURL host.");
        }

        if (!context.PinnedEd25519PublicKeys.TryGetValue(m.SigningKeyId, out byte[]? publicKeyBytes))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Unknown or untrusted signingKeyID.");
        }

        byte[] signatureBytes;
        try
        {
            signatureBytes = Convert.FromBase64String(envelope.Signature);
        }
        catch (FormatException)
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Malformed base64 signature.");
        }

        byte[] payload = BuildCanonicalSigningPayload(m);
        var verifier = new Ed25519Signer();
        verifier.Init(forSigning: false, new Ed25519PublicKeyParameters(publicKeyBytes, 0));
        verifier.BlockUpdate(payload, 0, payload.Length);
        if (!verifier.VerifySignature(signatureBytes))
        {
            return Fail(DiagnosticCode.UpdateSignatureInvalid, "Ed25519 signature verification failed.");
        }

        return new ManifestVerificationResult(true, urgency, null, null);
    }

    public static bool VerifyPayloadSha256(ReadOnlySpan<byte> payloadBytes, string expectedLowerHexSha256)
    {
        if (string.IsNullOrWhiteSpace(expectedLowerHexSha256) || expectedLowerHexSha256.Length != 64)
        {
            return false;
        }

        byte[] actualHash = SHA256.HashData(payloadBytes);
        string actualLowerHex = Convert.ToHexString(actualHash).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(actualLowerHex),
            Encoding.ASCII.GetBytes(expectedLowerHexSha256.ToLowerInvariant()));
    }

    private static bool IsLowerHex(string s)
    {
        foreach (char c in s)
        {
            bool ok = (c is >= '0' and <= '9') || (c is >= 'a' and <= 'f');
            if (!ok) return false;
        }

        return true;
    }

    private static ManifestVerificationResult Fail(string code, string reason)
        => new(false, null, code, reason);
}
