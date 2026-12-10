using System.Net;
using System.Net.Http.Headers;
using System.Runtime.Versioning;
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
                Timeout = TimeSpan.FromSeconds(30)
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

        var latestUri = new Uri($"https://api.github.com/repos/{repositorySlug}/releases/latest");
        try
        {
            using HttpResponseMessage releaseResponse = await SendWithAllowlistedRedirectsAsync(latestUri, cancellationToken).ConfigureAwait(false);
            if (!releaseResponse.IsSuccessStatusCode)
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateCheckFailed, $"HTTP {(int)releaseResponse.StatusCode}");
            }

            string releaseJson = await releaseResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            using JsonDocument doc = JsonDocument.Parse(releaseJson);
            JsonElement root = doc.RootElement;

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
            bool payloadAssetPresent = false;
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
                        payloadAssetPresent = true;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(manifestUrl) || !payloadAssetPresent)
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateSignatureInvalid, "Required release assets missing.");
            }

            if (!Uri.TryCreate(manifestUrl, UriKind.Absolute, out Uri? manifestUri)
                || !UpdateManifestVerifier.IsAllowedDownloadUri(manifestUri))
            {
                return new UpdateCheckOutcome(false, false, null, null, DiagnosticCode.UpdateSignatureInvalid, "Untrusted manifest URL host.");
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

            return new UpdateCheckOutcome(true, true, envelope, verification.Urgency, null, null);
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

    public async Task<HttpResponseMessage> SendWithAllowlistedRedirectsAsync(Uri initialUri, CancellationToken cancellationToken)
    {
        Uri current = initialUri;
        for (int hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!UpdateManifestVerifier.IsAllowedDownloadUri(current))
            {
                throw new HttpRequestException("Redirect or request host is not on the HTTPS allowlist.");
            }

            HttpResponseMessage response = await _httpClient.GetAsync(current, cancellationToken).ConfigureAwait(false);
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

    private static bool IsRedirect(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.MovedPermanently
            or HttpStatusCode.Found
            or HttpStatusCode.SeeOther
            or HttpStatusCode.TemporaryRedirect
            or HttpStatusCode.PermanentRedirect;
}
