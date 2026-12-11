using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.State;
using Xunit;

namespace PasswordMonitor.Windows.Tests.State;

public sealed class AppStateReducerTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Tier", "Unit")]
    public void Reduce_CriticalUpdateOverridesNormalPasswordStatus()
    {
        var snapshot = new PasswordStatusSnapshot(
            NowUtc.AddDays(-5),
            NowUtc.AddDays(25),
            PasswordDataSource.Live,
            NowUtc,
            true);

        AppSemanticState state = AppStateReducer.Reduce(new AppStateInput(
            IdentityEnvironmentMode.ClassicAdDomain,
            IsChecking: false,
            DomainReachabilityConfirmed: true,
            Snapshot: snapshot,
            WarningThresholdDays: 7,
            UpdateBanner: UpdateBannerState.CriticalRequired,
            AvailableUpdateVersion: "1.0.1",
            DiagnosticCode: null,
            IsFatalError: false,
            ReferenceUtc: NowUtc,
            TimeZone: TimeZoneInfo.Utc));

        Assert.Equal(AppStatusKind.CriticalUpdateRequired, state.StatusKind);
        Assert.Equal(PasswordChangeGateState.BlockedCriticalUpdate, state.PasswordChangeGate);
        Assert.Equal("1.0.1", state.AvailableUpdateVersion);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void Reduce_EntraCloudOnlyAndLocalWorkgroupMapToExplicitStates()
    {
        AppSemanticState entra = AppStateReducer.Reduce(new AppStateInput(
            IdentityEnvironmentMode.EntraCloudOnly,
            false, false, null, 7, UpdateBannerState.None, null, DiagnosticCode.AdUnsupportedEntraOnly, false, NowUtc, TimeZoneInfo.Utc));
        Assert.Equal(AppStatusKind.UnsupportedIdentity, entra.StatusKind);
        Assert.Equal(PasswordChangeGateState.BlockedUnsupportedIdentity, entra.PasswordChangeGate);

        AppSemanticState local = AppStateReducer.Reduce(new AppStateInput(
            IdentityEnvironmentMode.LocalWorkgroup,
            false, false, null, 7, UpdateBannerState.None, null, DiagnosticCode.AdNoDomain, false, NowUtc, TimeZoneInfo.Utc));
        Assert.Equal(AppStatusKind.NoDomain, local.StatusKind);
        Assert.Equal(PasswordChangeGateState.BlockedUnsupportedIdentity, local.PasswordChangeGate);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void Reduce_OfflineCacheDisablesPasswordChangeAndPreservesWeekendGuard()
    {
        var fridayEvening = new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);
        var offlineSnapshot = new PasswordStatusSnapshot(
            fridayEvening.AddDays(-30),
            fridayEvening,
            PasswordDataSource.OfflineCache,
            NowUtc.AddHours(-2),
            true);

        AppSemanticState state = AppStateReducer.Reduce(new AppStateInput(
            IdentityEnvironmentMode.ClassicAdDomain,
            false,
            DomainReachabilityConfirmed: false,
            Snapshot: offlineSnapshot,
            WarningThresholdDays: 7,
            UpdateBanner: UpdateBannerState.None,
            AvailableUpdateVersion: null,
            DiagnosticCode: DiagnosticCode.AdDcUnavailable,
            IsFatalError: false,
            ReferenceUtc: NowUtc,
            TimeZone: TimeZoneInfo.Utc));

        Assert.Equal(AppStatusKind.OfflineCache, state.StatusKind);
        Assert.True(state.IsWeekendGuardActive);
        Assert.Equal(PasswordChangeGateState.BlockedDomainUnconfirmed, state.PasswordChangeGate);
    }
}
