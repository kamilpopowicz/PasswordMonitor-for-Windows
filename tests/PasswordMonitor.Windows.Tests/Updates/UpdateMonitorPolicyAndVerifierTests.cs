using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Updates;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Updates;

public sealed class UpdateMonitorPolicyAndVerifierTests
{
    [Fact]
    [Trait("Tier", "Unit")]
    public void DefaultAutomaticUpdateCheckSuccessCooldownIs24Hours()
    {
        Assert.Equal(TimeSpan.FromHours(24), UpdateMonitorPolicy.DefaultSuccessCooldown);

        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var stateJustBefore = new UpdatePersistedState(LastAutomaticCheckAtUtc: now.AddSeconds(-(24 * 3600 - 1)));
        var stateAtBoundary = new UpdatePersistedState(LastAutomaticCheckAtUtc: now.AddHours(-24));

        Assert.False(UpdateMonitorPolicy.ShouldRunAutomaticCheck(true, stateJustBefore, now));
        Assert.True(UpdateMonitorPolicy.ShouldRunAutomaticCheck(true, stateAtBoundary, now));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void FailureCooldownInFlightAndCriticalRemindLaterFollowContract()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        // Failure retry after 1h instead of 24h
        var recentErr = new UpdatePersistedState(LastBackgroundErrorAtUtc: now.AddMinutes(-59));
        var elapsedErr = new UpdatePersistedState(LastBackgroundErrorAtUtc: now.AddHours(-1));
        Assert.False(UpdateMonitorPolicy.ShouldRunAutomaticCheck(true, recentErr, now));
        Assert.True(UpdateMonitorPolicy.ShouldRunAutomaticCheck(true, elapsedErr, now));

        // In-flight deduplication (2m TTL)
        var inFlight = new UpdatePersistedState(InFlightClaimedAtUtc: now.AddSeconds(-90));
        Assert.False(UpdateMonitorPolicy.ShouldRunAutomaticCheck(true, inFlight, now));

        // Normal remind-later suppresses normal for 7 days, never suppresses critical
        UpdatePersistedState reminded = UpdateMonitorPolicy.ApplyRemindLater(new UpdatePersistedState(), now);
        Assert.True(UpdateMonitorPolicy.ShouldSuppressPromptForRemindLater(UpdateUrgency.Normal, reminded, now.AddDays(6)));
        Assert.False(UpdateMonitorPolicy.ShouldSuppressPromptForRemindLater(UpdateUrgency.Normal, reminded, now.AddDays(7)));
        Assert.False(UpdateMonitorPolicy.ShouldSuppressPromptForRemindLater(UpdateUrgency.Critical, reminded, now.AddMinutes(5)));
    }

    [Fact]
    [Trait("Tier", "SecurityNegative")]
    public void VerifyEnvelope_AcceptsValidEd25519SignatureAndRejectsTamperingDowngradeAndUntrustedHosts()
    {
        var gen = new Ed25519KeyPairGenerator();
        gen.Init(new Ed25519KeyGenerationParameters(new SecureRandom()));
        var keyPair = gen.GenerateKeyPair();
        byte[] privBytes = ((Ed25519PrivateKeyParameters)keyPair.Private).GetEncoded();
        byte[] pubBytes = ((Ed25519PublicKeyParameters)keyPair.Public).GetEncoded();

        byte[] fakePayload = Encoding.UTF8.GetBytes("signed-msix-payload-bytes");
        string sha256 = Convert.ToHexString(SHA256.HashData(fakePayload)).ToLowerInvariant();

        var manifest = new WindowsUpdateManifest(
            ManifestVersion: 1,
            Platform: "windows",
            Version: "1.1.0",
            Tag: "v1.1.0",
            AssetName: "PasswordMonitorForWindows.msixbundle",
            AssetSha256: sha256,
            InstallerType: "msix",
            PackageIdentityName: "KamilPopowicz.PasswordMonitorForWindows",
            PublisherSubject: "CN=Kamil Popowicz",
            MinimumWindowsVersion: "10.0.19041.0",
            SigningKeyId: "passwordmonitor-windows-2026-12",
            Urgency: "critical",
            ReleaseNotesUrl: "https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/releases/tag/v1.1.0");

        string sig = UpdateManifestVerifier.SignManifest(manifest, privBytes);
        var envelope = new SignedUpdateManifestEnvelope(manifest, sig);

        var context = new ManifestVerificationContext(
            InstalledVersion: "1.0.0",
            ExpectedReleaseTag: "v1.1.0",
            ExpectedAssetName: "PasswordMonitorForWindows.msixbundle",
            ExpectedPackageIdentityName: "KamilPopowicz.PasswordMonitorForWindows",
            ExpectedPublisherSubject: "CN=Kamil Popowicz",
            CurrentWindowsVersion: new Version(10, 0, 26100, 0),
            PinnedEd25519PublicKeys: new Dictionary<string, byte[]> { ["passwordmonitor-windows-2026-12"] = pubBytes });

        ManifestVerificationResult valid = UpdateManifestVerifier.VerifyEnvelope(envelope, context);
        Assert.True(valid.IsValid);
        Assert.Equal(UpdateUrgency.Critical, valid.Urgency);
        Assert.True(UpdateManifestVerifier.VerifyPayloadSha256(fakePayload, sha256));
        Assert.False(UpdateManifestVerifier.VerifyPayloadSha256(Encoding.UTF8.GetBytes("tampered"), sha256));

        // Tampered urgency fails signature verification
        var tamperedEnvelope = new SignedUpdateManifestEnvelope(manifest with { Urgency = "normal" }, sig);
        ManifestVerificationResult tamperedResult = UpdateManifestVerifier.VerifyEnvelope(tamperedEnvelope, context);
        Assert.False(tamperedResult.IsValid);
        Assert.Equal(DiagnosticCode.UpdateSignatureInvalid, tamperedResult.DiagnosticCode);

        // Downgrade rejected
        ManifestVerificationResult downgrade = UpdateManifestVerifier.VerifyEnvelope(envelope, context with { InstalledVersion = "1.2.0" });
        Assert.False(downgrade.IsValid);
        Assert.Equal(DiagnosticCode.UpdateDowngradeRejected, downgrade.DiagnosticCode);

        // Untrusted redirect/host rejected
        Assert.True(UpdateManifestVerifier.IsAllowedDownloadUri(new Uri("https://objects.githubusercontent.com/file.msixbundle")));
        Assert.False(UpdateManifestVerifier.IsAllowedDownloadUri(new Uri("http://github.com/file.msixbundle")));
        Assert.False(UpdateManifestVerifier.IsAllowedDownloadUri(new Uri("https://evil.example.com/file.msixbundle")));
    }
}
