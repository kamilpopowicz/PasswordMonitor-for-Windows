using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.State;
using PasswordMonitor.Windows.Core.Storage;

namespace PasswordMonitor.Windows.Core.Directory;

public sealed record CoordinatedStatusResult(
    IdentityEnvironmentMode IdentityMode,
    bool DomainReachabilityConfirmed,
    PasswordStatusSnapshot? Snapshot,
    string? DiagnosticCode);

/// <summary>
/// Orchestrates AD reads with a bounded timeout (default 30s), request-scoped in-flight deduplication,
/// unconfirmed-at-launch domain reachability gating, and per-user offline cache fallback.
/// </summary>
public sealed class DirectoryReadCoordinator
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    private readonly IActiveDirectoryProvider _provider;
    private readonly IPasswordStatusCache _cache;
    private readonly ILogService? _logger;
    private readonly TimeSpan _timeout;
    private readonly object _gate = new();

    private Task<CoordinatedStatusResult>? _inFlightTask;
    private bool _domainReachabilityConfirmed;

    public DirectoryReadCoordinator(
        IActiveDirectoryProvider provider,
        IPasswordStatusCache cache,
        ILogService? logger = null,
        TimeSpan? timeout = null)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger;
        _timeout = timeout ?? DefaultTimeout;
    }

    public bool DomainReachabilityConfirmed
    {
        get
        {
            lock (_gate)
            {
                return _domainReachabilityConfirmed;
            }
        }
    }

    public Task<CoordinatedStatusResult> RefreshAsync(
        int configuredMaxPasswordAgeDays,
        CancellationToken cancellationToken = default)
    {
        Task<CoordinatedStatusResult> sharedTask;
        lock (_gate)
        {
            if (_inFlightTask is not null && !_inFlightTask.IsCompleted)
            {
                sharedTask = _inFlightTask;
            }
            else
            {
                sharedTask = ExecuteRefreshCoreAsync(configuredMaxPasswordAgeDays);
                _inFlightTask = sharedTask;
            }
        }

        return sharedTask.WaitAsync(cancellationToken);
    }

    private async Task<CoordinatedStatusResult> ExecuteRefreshCoreAsync(int configuredMaxPasswordAgeDays)
    {
        using var cts = new CancellationTokenSource(_timeout);
        try
        {
            IdentityEnvironmentMode mode = await _provider.DetectIdentityEnvironmentAsync(cts.Token).ConfigureAwait(false);
            if (mode == IdentityEnvironmentMode.LocalWorkgroup)
            {
                SetDomainConfirmed(false);
                _logger?.Log(LogSeverity.Info, "Directory", "No domain context detected (local workgroup).", DiagnosticCode.AdNoDomain);
                return new CoordinatedStatusResult(mode, false, null, DiagnosticCode.AdNoDomain);
            }

            if (mode == IdentityEnvironmentMode.EntraCloudOnly)
            {
                SetDomainConfirmed(false);
                _logger?.Log(LogSeverity.Info, "Directory", "Unsupported cloud-only Entra identity detected.", DiagnosticCode.AdUnsupportedEntraOnly);
                return new CoordinatedStatusResult(mode, false, null, DiagnosticCode.AdUnsupportedEntraOnly);
            }

            DirectoryReadResult live = await _provider
                .ReadCurrentUserPasswordStatusAsync(configuredMaxPasswordAgeDays, cts.Token)
                .ConfigureAwait(false);

            if (live.Succeeded && live.Snapshot is not null)
            {
                SetDomainConfirmed(true);
                await PersistCacheSafelyAsync(live.Snapshot).ConfigureAwait(false);
                _logger?.Log(LogSeverity.Info, "Directory", "Live AD password status refreshed.");
                return new CoordinatedStatusResult(live.IdentityMode, true, live.Snapshot, null);
            }

            SetDomainConfirmed(false);
            string failureCode = live.DiagnosticCode ?? DiagnosticCode.AdDcUnavailable;
            return await FallbackToCacheAsync(live.IdentityMode, failureCode).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            SetDomainConfirmed(false);
            _logger?.Log(LogSeverity.Warning, "Directory", "Active Directory read timed out; falling back to offline cache.", DiagnosticCode.AdTimeout);
            return await FallbackToCacheAsync(IdentityEnvironmentMode.ClassicAdDomain, DiagnosticCode.AdTimeout).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            SetDomainConfirmed(false);
            _logger?.Log(LogSeverity.Warning, "Directory", "Active Directory read failed; falling back to offline cache.", DiagnosticCode.AdReadFailed);
            return await FallbackToCacheAsync(IdentityEnvironmentMode.ClassicAdDomain, DiagnosticCode.AdReadFailed).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                if (_inFlightTask is not null && _inFlightTask.IsCompleted)
                {
                    _inFlightTask = null;
                }
            }
        }
    }

    private async Task PersistCacheSafelyAsync(PasswordStatusSnapshot snapshot)
    {
        try
        {
            var cached = new CachedPasswordStatus(
                SchemaVersion: 1,
                LastSetUtc: snapshot.LastSetUtc,
                ExpirationUtc: snapshot.ExpirationUtc,
                ComputedFromAdPolicy: snapshot.ComputedFromAdPolicy,
                AccountFlag: snapshot.AccountFlag,
                FetchedAtUtc: snapshot.FetchedAtUtc,
                MaskedDomainHint: snapshot.MaskedDomainHint);
            await _cache.SaveAsync(cached).ConfigureAwait(false);
        }
        catch (IOException)
        {
            _logger?.Log(LogSeverity.Warning, "Cache", "Failed to persist offline password cache.", DiagnosticCode.CacheWriteFailed);
        }
        catch (UnauthorizedAccessException)
        {
            _logger?.Log(LogSeverity.Warning, "Cache", "Access denied while persisting offline password cache.", DiagnosticCode.CacheWriteFailed);
        }
    }

    private async Task<CoordinatedStatusResult> FallbackToCacheAsync(
        IdentityEnvironmentMode mode,
        string failureCode)
    {
        CachedPasswordStatus? cached = await _cache.LoadAsync().ConfigureAwait(false);
        if (cached is not null)
        {
            var offlineSnapshot = new PasswordStatusSnapshot(
                LastSetUtc: cached.LastSetUtc,
                ExpirationUtc: cached.ExpirationUtc,
                Source: PasswordDataSource.OfflineCache,
                FetchedAtUtc: cached.FetchedAtUtc,
                ComputedFromAdPolicy: cached.ComputedFromAdPolicy,
                AccountFlag: cached.AccountFlag,
                MaskedDomainHint: cached.MaskedDomainHint);

            _logger?.Log(LogSeverity.Info, "Directory", "Domain controller unavailable; loaded cached password status.", failureCode);
            return new CoordinatedStatusResult(mode, false, offlineSnapshot, failureCode);
        }

        _logger?.Log(LogSeverity.Warning, "Directory", "Domain controller unavailable and no cached status exists.", failureCode);
        return new CoordinatedStatusResult(mode, false, null, failureCode);
    }

    private void SetDomainConfirmed(bool confirmed)
    {
        lock (_gate)
        {
            _domainReachabilityConfirmed = confirmed;
        }
    }
}
