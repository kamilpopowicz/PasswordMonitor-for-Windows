using System.Security.Cryptography;
using System.Text.Json;
using PasswordMonitor.Windows.Core.Updates;

namespace PasswordMonitor.Windows.ManifestSigner;

public static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static int Main(string[] args)
    {
        var parsed = ParseArgs(args);
        if (!parsed.TryGetValue("asset-path", out string? assetPath)
            || !parsed.TryGetValue("version", out string? version)
            || !parsed.TryGetValue("key-id", out string? keyId)
            || !parsed.TryGetValue("output", out string? outputPath))
        {
            Console.Error.WriteLine("Usage: ManifestSigner --asset-path <file> --version <semver> --key-id <id> --output <json> [--urgency normal|critical] [--package-identity <id>] [--publisher <subject>] [--min-windows <ver>] [--repo <owner/repo>]");
            return 2;
        }

        if (!File.Exists(assetPath))
        {
            Console.Error.WriteLine($"Asset file not found: {assetPath}");
            return 1;
        }

        string? privateKeyBase64 = Environment.GetEnvironmentVariable("UPDATE_MANIFEST_PRIVATE_KEY_BASE64");
        if (string.IsNullOrWhiteSpace(privateKeyBase64))
        {
            Console.Error.WriteLine("UPDATE_MANIFEST_PRIVATE_KEY_BASE64 environment variable is required.");
            return 1;
        }

        byte[] privateKey = Convert.FromBase64String(privateKeyBase64.Trim());
        if (privateKey.Length != 32)
        {
            Console.Error.WriteLine("Ed25519 private key must be exactly 32 raw bytes (base64-encoded).");
            return 1;
        }

        string urgency = parsed.TryGetValue("urgency", out string? u) && u is "normal" or "critical" ? u : "normal";
        string repo = parsed.TryGetValue("repo", out string? r) ? r : "kamilpopowicz/PasswordMonitor-for-Windows";
        string packageIdentity = parsed.TryGetValue("package-identity", out string? pid) ? pid : "KamilPopowicz.PasswordMonitorForWindows";
        string publisher = parsed.TryGetValue("publisher", out string? pub) ? pub : "CN=Kamil Popowicz";
        string minWindows = parsed.TryGetValue("min-windows", out string? minWin) ? minWin : "10.0.19041.0";

        byte[] assetBytes = File.ReadAllBytes(assetPath);
        string sha256 = Convert.ToHexString(SHA256.HashData(assetBytes)).ToLowerInvariant();
        string tag = version.StartsWith('v') ? version : $"v{version}";
        string cleanVersion = version.TrimStart('v', 'V');

        var manifest = new WindowsUpdateManifest(
            ManifestVersion: 1,
            Platform: "windows",
            Version: cleanVersion,
            Tag: tag,
            AssetName: Path.GetFileName(assetPath),
            AssetSha256: sha256,
            InstallerType: "msix",
            PackageIdentityName: packageIdentity,
            PublisherSubject: publisher,
            MinimumWindowsVersion: minWindows,
            SigningKeyId: keyId,
            Urgency: urgency,
            ReleaseNotesUrl: $"https://github.com/{repo}/releases/tag/{tag}");

        string signature = UpdateManifestVerifier.SignManifest(manifest, privateKey);
        var envelope = new SignedUpdateManifestEnvelope(manifest, signature);
        string json = JsonSerializer.Serialize(envelope, JsonOptions);

        string? outDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrWhiteSpace(outDir))
        {
            Directory.CreateDirectory(outDir);
        }

        File.WriteAllText(outputPath, json);
        Console.WriteLine($"Signed manifest written to {outputPath} (tag={tag}, urgency={urgency}, sha256={sha256}).");
        return 0;
    }

    private static Dictionary<string, string> ParseArgs(string[] args)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i].StartsWith("--", StringComparison.Ordinal))
            {
                map[args[i][2..]] = args[i + 1];
                i++;
            }
        }

        return map;
    }
}
