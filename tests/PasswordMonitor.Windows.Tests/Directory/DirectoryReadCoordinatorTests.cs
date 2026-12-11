using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Directory;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.State;
using PasswordMonitor.Windows.Core.Storage;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Directory;

public sealed class DirectoryReadCoordinatorTests
{
    private sealed class FakeCache : IPasswordStatusCache
    {
        public CachedPasswordStatus? Stored { get; set; }

        public Task<CachedPasswordStatus?> LoadAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Stored);

        public Task SaveAsync(CachedPasswordStatus status, CancellationToken cancellationToken = default)
        {
            Stored = status;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(CancellationToken cancellationToken = default)
        {
            Stored = null;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAdProvider : IActiveDirectoryProvider
    {
        private readonly Func<CancellationToken, Task<DirectoryReadResult>> _handler;
        private readonly IdentityEnvironmentMode _mode;
        public int CallCount { get; private set; }

        public FakeAdProvider(
            IdentityEnvironmentMode mode,
            Func<CancellationToken, Task<DirectoryReadResult>> handler)
        {
            _mode = mode;
            _handler = handler;
        }

        public Task<IdentityEnvironmentMode> DetectIdentityEnvironmentAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_mode);

        public async Task<DirectoryReadResult> ReadCurrentUserPasswordStatusAsync(
            int configuredMaxPasswordAgeDays,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return await _handler(cancellationToken).ConfigureAwait(false);
        }
    }

    [Fact]
    [Trait("Tier", "MockedIntegration")]
    public async Task RefreshAsync_LiveSuccessPersistsCacheAndConfirmsDomain()
    {
        var now = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
        var snapshot = new PasswordStatusSnapshot(now.AddDays(-10), now.AddDays(20), PasswordDataSource.Live, now, true);
        var cache = new FakeCache();
        var provider = new FakeAdProvider(
            IdentityEnvironmentMode.ClassicAdDomain,
            _ => Task.FromResult(new DirectoryReadResult(true, IdentityEnvironmentMode.ClassicAdDomain, snapshot, null)));

        var coordinator = new DirectoryReadCoordinator(provider, cache);
        Assert.False(coordinator.DomainReachabilityConfirmed);

        CoordinatedStatusResult result = await coordinator.RefreshAsync(30);

        Assert.True(result.DomainReachabilityConfirmed);
        Assert.True(coordinator.DomainReachabilityConfirmed);
        Assert.Equal(PasswordDataSource.Live, result.Snapshot?.Source);
        Assert.NotNull(cache.Stored);
    }

    [Fact]
    [Trait("Tier", "MockedIntegration")]
    public async Task RefreshAsync_DcUnavailableFallsBackToOfflineCache()
    {
        var fetchedAt = new DateTimeOffset(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);
        var cache = new FakeCache
        {
            Stored = new CachedPasswordStatus(1, fetchedAt.AddDays(-20), fetchedAt.AddDays(10), true, PasswordAccountFlag.Normal, fetchedAt, "c***m")
        };
        var provider = new FakeAdProvider(
            IdentityEnvironmentMode.ClassicAdDomain,
            _ => Task.FromResult(new DirectoryReadResult(false, IdentityEnvironmentMode.ClassicAdDomain, null, DiagnosticCode.AdDcUnavailable)));

        var coordinator = new DirectoryReadCoordinator(provider, cache);
        CoordinatedStatusResult result = await coordinator.RefreshAsync(30);

        Assert.False(result.DomainReachabilityConfirmed);
        Assert.Equal(DiagnosticCode.AdDcUnavailable, result.DiagnosticCode);
        Assert.Equal(PasswordDataSource.OfflineCache, result.Snapshot?.Source);
        Assert.Equal(fetchedAt, result.Snapshot?.FetchedAtUtc);
    }

    [Fact]
    [Trait("Tier", "MockedIntegration")]
    public async Task RefreshAsync_DeduplicatesConcurrentInFlightCalls()
    {
        var now = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
        var snapshot = new PasswordStatusSnapshot(now.AddDays(-10), now.AddDays(20), PasswordDataSource.Live, now, true);
        var gate = new TaskCompletionSource<DirectoryReadResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        var provider = new FakeAdProvider(IdentityEnvironmentMode.ClassicAdDomain, _ => gate.Task);
        var coordinator = new DirectoryReadCoordinator(provider, new FakeCache());

        Task<CoordinatedStatusResult>[] calls = Enumerable.Range(0, 5)
            .Select(_ => coordinator.RefreshAsync(30))
            .ToArray();

        await Task.Delay(30);
        gate.SetResult(new DirectoryReadResult(true, IdentityEnvironmentMode.ClassicAdDomain, snapshot, null));
        CoordinatedStatusResult[] results = await Task.WhenAll(calls);

        Assert.Equal(1, provider.CallCount);
        Assert.All(results, r => Assert.True(r.DomainReachabilityConfirmed));
    }

    [Fact]
    [Trait("Tier", "MockedIntegration")]
    public async Task RefreshAsync_TimeoutFallsBackToCacheWithTimeoutCode()
    {
        var cache = new FakeCache();
        var provider = new FakeAdProvider(
            IdentityEnvironmentMode.ClassicAdDomain,
            async ct =>
            {
                await Task.Delay(TimeSpan.FromSeconds(5), ct).ConfigureAwait(false);
                return new DirectoryReadResult(false, IdentityEnvironmentMode.ClassicAdDomain, null, DiagnosticCode.AdReadFailed);
            });

        var coordinator = new DirectoryReadCoordinator(provider, cache, timeout: TimeSpan.FromMilliseconds(50));
        CoordinatedStatusResult result = await coordinator.RefreshAsync(30);

        Assert.False(result.DomainReachabilityConfirmed);
        Assert.Equal(DiagnosticCode.AdTimeout, result.DiagnosticCode);
    }
}
