using System.Net;
using System.Net.Http.Headers;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Updates;

namespace PasswordMonitor.Windows.Platform.Updates;

public sealed record UpdateCheckOutcome(
    bool Succeeded,
    bool UpdateAvailable,
    SignedUpdateManifestEnvelope? VerifiedEnvelope,
    UpdateUrgency? Urgency,
    string? DiagnosticCode,
    string? FailureReason,
    Uri? PayloadDownloadUri = null);

public sealed record UpdateDownloadResult(
    bool Succeeded,
    string? LocalZipPath,
    string? DiagnosticCode,
    string? FailureReason);

/// <summary>
/// HTTPS GitHub Releases update client enforcing strict redirect allowlisting,
/// Ed25519 manifest signature verification, and SHA-256 payload integrity (Contract #1).
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class GitHubReleaseUpdateClient : IDisposable
{
    private const int MaxRedirects = 5;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsClient;

    public GitHubReleaseUpdateClient(HttpClient? httpClient = null)
    {
        if (httpClient is not null)
        {
            _httpClient = httpClient;
            _ownsClient = false;
        }
        else
        {
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseProxy = true
            };
            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(60)
            };
            _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PasswordMonitorForWindows", "1.0"));
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            _ownsClient = true;
        }
    }

    public async Task<UpdateCheckOutcome> CheckLatestReleaseAsync(
        string repositorySlug,
        ManifestVerificationContext baseContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repositorySlug);
        ArgumentNullException.ThrowIfNull(baseContext);

        Uri releaseEndpoint = baseContext.AllowPreReleases
            ? new Uri($"https://api.github.com/repos/{repositorySlug}/releases?per_page=10")
            : new Uri($"https://api.github.com/repos/{repositorySlug}/releases/latest");

        try
        {
            using HttpResponseMessage releaseResponse = await SendWithAllowlistedRedirectsAsync(releaseEndpoint, cancellationToken).ConfigureAwait(false);
            if (!releaseResponse.IsSuccessStatusCode)
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateCheckFailed, $"HTTP {(int)releaseResponse.StatusCode}");
            }

            string releaseJson = await releaseResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            using JsonDocument doc = JsonDocument.Parse(releaseJson);
            JsonElement? selectedRelease = SelectTargetRelease(doc.RootElement, baseContext.AllowPreReleases);
            if (!selectedRelease.HasValue)
            {
                return new UpdateCheckOutcome(true, false, null, null, null, null);
            }

            JsonElement root = selectedRelease.Value;
            string? tagName = root.TryGetProperty("tag_name", out JsonElement tagEl) ? tagEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(tagName))
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateCheckFailed, "Missing tag_name in release metadata.");
            }

            if (SemVer.TryParse(baseContext.InstalledVersion, out SemVer installed)
                && SemVer.TryParse(tagName, out SemVer remote)
                && remote.CompareTo(installed) <= 0)
            {
                return new UpdateCheckOutcome(true, false, null, null, null, null);
            }

            string? manifestUrl = null;
            string? payloadUrl = null;
            if (root.TryGetProperty("assets", out JsonElement assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement asset in assetsEl.EnumerateArray())
                {
                    string? name = asset.TryGetProperty("name", out JsonElement nameEl) ? nameEl.GetString() : null;
                    string? downloadUrl = asset.TryGetProperty("browser_download_url", out JsonElement urlEl) ? urlEl.GetString() : null;

                    if (string.Equals(name, "PasswordMonitorForWindows.update-manifest.json", StringComparison.Ordinal))
                    {
                        manifestUrl = downloadUrl;
                    }
                    else if (string.Equals(name, baseContext.ExpectedAssetName, StringComparison.Ordinal))
                    {
                        payloadUrl = downloadUrl;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(manifestUrl) || string.IsNullOrWhiteSpace(payloadUrl))
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateSignatureInvalid, "Required signed release assets missing.");
            }

            if (!Uri.TryCreate(manifestUrl, UriKind.Absolute, out Uri? manifestUri)
                || !UpdateManifestVerifier.IsAllowedDownloadUri(manifestUri)
                || !Uri.TryCreate(payloadUrl, UriKind.Absolute, out Uri? payloadUri)
                || !UpdateManifestVerifier.IsAllowedDownloadUri(payloadUri))
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateSignatureInvalid, "Untrusted manifest or payload URL host.");
            }

            using HttpResponseMessage manifestResponse = await SendWithAllowlistedRedirectsAsync(manifestUri, cancellationToken).ConfigureAwait(false);
            if (!manifestResponse.IsSuccessStatusCode)
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateCheckFailed, "Failed to download signed manifest.");
            }

            string manifestJson = await manifestResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            SignedUpdateManifestEnvelope? envelope = JsonSerializer.Deserialize<SignedUpdateManifestEnvelope>(manifestJson);
            ManifestVerificationContext effectiveContext = baseContext with { ExpectedReleaseTag = tagName };
            ManifestVerificationResult verification = UpdateManifestVerifier.VerifyEnvelope(envelope, effectiveContext);

            if (!verification.IsValid)
            {
                return new UpdateCheckOutcome(false, false, null, null, verification.DiagnosticCode, verification.FailureReason);
            }

            return new UpdateCheckOutcome(true, true, envelope, verification.Urgency, null, null, payloadUri);
        }
        catch (HttpRequestException)
        {
            return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateCheckFailed, "Network error while checking for updates.");
        }
        catch (TaskCanceledException)
        {
            return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateCheckFailed, "Update check timed out.");
        }
        catch (JsonException)
        {
            return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateSignatureInvalid, "Malformed release or manifest JSON.");
        }
    }

    public async Task<UpdateDownloadResult> DownloadAndVerifyPayloadAsync(
        Uri payloadUri,
        string expectedSha256,
        string destinationZipPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payloadUri);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedSha256);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationZipPath);

        if (!UpdateManifestVerifier.IsAllowedDownloadUri(payloadUri))
        {
            return new UpdateDownloadResult(false, null, DiagnosticCode.UpdateSignatureInvalid, "Payload download host not on HTTPS allowlist.");
        }

        try
        {
            using HttpResponseMessage response = await SendWithAllowlistedRedirectsAsync(payloadUri, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return new UpdateDownloadResult(false, null, DiagnosticCode.UpdateCheckFailed, $"HTTP {(int)response.StatusCode} downloading update package.");
            }

            string? dir = Path.GetDirectoryName(destinationZipPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }

            await using (Stream remoteStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
            await using (var fileStream = new FileStream(destinationZipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await remoteStream.CopyToAsync(fileStream, cancellationToken).ConfigureAwait(false);
            }

            string actualSha256;
            await using (var readStream = new FileStream(destinationZipPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] hash = await SHA256.HashDataAsync(readStream, cancellationToken).ConfigureAwait(false);
                actualSha256 = Convert.ToHexString(hash).ToLowerInvariant();
            }

            if (!string.Equals(actualSha256, expectedSha256.Trim().ToLowerInvariant(), StringComparison.Ordinal))
            {
                TryDeleteFile(destinationZipPath);
                return new UpdateDownloadResult(false, null, DiagnosticCode.UpdateHashMismatch, "Downloaded update archive failed SHA-256 verification.");
            }

            return new UpdateDownloadResult(true, destinationZipPath, null, null);
        }
        catch (HttpRequestException)
        {
            TryDeleteFile(destinationZipPath);
            return new UpdateDownloadResult(false, null, DiagnosticCode.UpdateCheckFailed, "Network error while downloading update package.");
        }
        catch (TaskCanceledException)
        {
            TryDeleteFile(destinationZipPath);
            return new UpdateDownloadResult(false, null, DiagnosticCode.UpdateCheckFailed, "Update download timed out.");
        }
        catch (IOException)
        {
            TryDeleteFile(destinationZipPath);
            return new UpdateDownloadResult(false, null, DiagnosticCode.UpdateInstallFailed, "Failed to save downloaded update package.");
        }
    }

    public async Task<HttpResponseMessage> SendWithAllowlistedRedirectsAsync(Uri initialUri, CancellationToken cancellationToken)
    {
        Uri current = initialUri;
        for (int hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!UpdateManifestVerifier.IsAllowedDownloadUri(current))
            {
                throw new HttpRequestException("Redirect or request host is not on the HTTPS allowlist.");
            }

            HttpResponseMessage response = await _httpClient.GetAsync(current, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (IsRedirect(response.StatusCode) && response.Headers.Location is not null)
            {
                Uri next = response.Headers.Location.IsAbsoluteUri
                    ? response.Headers.Location
                    : new Uri(current, response.Headers.Location);
                response.Dispose();
                current = next;
                continue;
            }

            return response;
        }

        throw new HttpRequestException("Too many redirects during update fetch.");
    }

    public void Dispose()
    {
        if (_ownsClient)
        {
            _httpClient.Dispose();
        }
    }

    private static JsonElement? SelectTargetRelease(JsonElement root, bool allowPreReleases)
    {
        if (root.ValueKind == JsonValueKind.Object)
        {
            bool isDraft = root.TryGetProperty("draft", out JsonElement d) && d.ValueKind == JsonValueKind.True;
            return isDraft ? null : root;
        }

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in root.EnumerateArray())
            {
                bool isDraft = item.TryGetProperty("draft", out JsonElement d) && d.ValueKind == JsonValueKind.True;
                if (isDraft)
                {
                    continue;
                }

                bool isPre = item.TryGetProperty("prerelease", out JsonElement p) && p.ValueKind == JsonValueKind.True;
                if (!allowPreReleases && isPre)
                {
                    continue;
                }

                return item;
            }
        }

        return null;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Ignore cleanup failure.
        }
    }

    private static bool IsRedirect(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.MovedPermanently
            or HttpStatusCode.Found
            or HttpStatusCode.SeeOther
            or HttpStatusCode.TemporaryRedirect
            or HttpStatusCode.PermanentRedirect;
}
