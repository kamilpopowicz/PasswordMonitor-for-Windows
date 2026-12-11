using PasswordMonitor.Windows.Core.Domain;

namespace PasswordMonitor.Windows.Core.State;

public enum AppStatusKind
{
    Checking,
    Healthy,
    Warning,
    Critical,
    Expired,
    PasswordNeverExpires,
    MustChangeAtNextLogon,
    OfflineCache,
    NoDomain,
    UnsupportedIdentity,
    VpnRequiredOrDcUnavailable,
    CriticalUpdateRequired,
    ErrorRecoverable,
    ErrorFatal
}

public enum UpdateBannerState
{
    None,
    Checking,
    UpToDate,
    NormalAvailable,
    CriticalRequired,
    BackgroundError
}

public enum PasswordChangeGateState
{
    Available,
    BlockedDomainUnconfirmed,
    BlockedUnsupportedIdentity,
    BlockedCriticalUpdate
}

public enum IdentityEnvironmentMode
{
    ClassicAdDomain,
    HybridEntraAd,
    EntraCloudOnly,
    LocalWorkgroup,
    Unknown
}

public sealed record AppSemanticState(
    AppStatusKind StatusKind,
    PasswordStatusSeverity? EffectiveSeverity,
    bool IsCheckingInBackground,
    bool IsWeekendGuardActive,
    PasswordChangeGateState PasswordChangeGate,
    UpdateBannerState UpdateBanner,
    int? DaysRemaining,
    RemainingDisplayUnit? RemainingUnit,
    double? RemainingProgress,
    DateTimeOffset? ExpirationUtc,
    DateTimeOffset? LastFetchedUtc,
    string? DiagnosticCode,
    string? AvailableUpdateVersion);
