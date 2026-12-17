using System.Globalization;
using PasswordMonitor.Windows.Core.Domain;

namespace PasswordMonitor.Windows.Core.State;

public sealed record AppStateInput(
    IdentityEnvironmentMode IdentityMode,
    bool IsChecking,
    bool DomainReachabilityConfirmed,
    PasswordStatusSnapshot? Snapshot,
    int WarningThresholdDays,
    UpdateBannerState UpdateBanner,
    string? AvailableUpdateVersion,
    string? DiagnosticCode,
    bool IsFatalError,
    DateTimeOffset ReferenceUtc,
    TimeZoneInfo? TimeZone = null,
    WorkdayAlertConfig? WorkdayConfig = null,
    CultureInfo? Culture = null);

public static class AppStateReducer
{
    public static AppSemanticState Reduce(AppStateInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.UpdateBanner == UpdateBannerState.CriticalRequired)
        {
            return new AppSemanticState(
                StatusKind: AppStatusKind.CriticalUpdateRequired,
                EffectiveSeverity: PasswordStatusSeverity.Critical,
                IsCheckingInBackground: input.IsChecking,
                IsWeekendGuardActive: false,
                PasswordChangeGate: PasswordChangeGateState.BlockedCriticalUpdate,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: null,
                RemainingUnit: null,
                RemainingProgress: null,
                ExpirationUtc: input.Snapshot?.ExpirationUtc,
                LastFetchedUtc: input.Snapshot?.FetchedAtUtc,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        if (input.IsFatalError)
        {
            return new AppSemanticState(
                StatusKind: AppStatusKind.ErrorFatal,
                EffectiveSeverity: PasswordStatusSeverity.Critical,
                IsCheckingInBackground: false,
                IsWeekendGuardActive: false,
                PasswordChangeGate: PasswordChangeGateState.BlockedDomainUnconfirmed,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: null,
                RemainingUnit: null,
                RemainingProgress: null,
                ExpirationUtc: null,
                LastFetchedUtc: null,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        if (input.IdentityMode == IdentityEnvironmentMode.LocalWorkgroup)
        {
            return new AppSemanticState(
                StatusKind: AppStatusKind.NoDomain,
                EffectiveSeverity: null,
                IsCheckingInBackground: input.IsChecking,
                IsWeekendGuardActive: false,
                PasswordChangeGate: PasswordChangeGateState.BlockedUnsupportedIdentity,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: null,
                RemainingUnit: null,
                RemainingProgress: null,
                ExpirationUtc: null,
                LastFetchedUtc: null,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        if (input.IdentityMode == IdentityEnvironmentMode.EntraCloudOnly)
        {
            return new AppSemanticState(
                StatusKind: AppStatusKind.UnsupportedIdentity,
                EffectiveSeverity: null,
                IsCheckingInBackground: input.IsChecking,
                IsWeekendGuardActive: false,
                PasswordChangeGate: PasswordChangeGateState.BlockedUnsupportedIdentity,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: null,
                RemainingUnit: null,
                RemainingProgress: null,
                ExpirationUtc: null,
                LastFetchedUtc: null,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        if (input.Snapshot is null)
        {
            AppStatusKind noSnapshotKind = input.IsChecking
                ? AppStatusKind.Checking
                : input.DiagnosticCode is not null
                    ? AppStatusKind.VpnRequiredOrDcUnavailable
                    : AppStatusKind.ErrorRecoverable;

            return new AppSemanticState(
                StatusKind: noSnapshotKind,
                EffectiveSeverity: noSnapshotKind == AppStatusKind.Checking ? null : PasswordStatusSeverity.Warning,
                IsCheckingInBackground: input.IsChecking,
                IsWeekendGuardActive: false,
                PasswordChangeGate: PasswordChangeGateState.BlockedDomainUnconfirmed,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: null,
                RemainingUnit: null,
                RemainingProgress: null,
                ExpirationUtc: null,
                LastFetchedUtc: null,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        PasswordChangeGateState passwordGate = input.DomainReachabilityConfirmed
            ? PasswordChangeGateState.Available
            : PasswordChangeGateState.BlockedDomainUnconfirmed;

        if (input.Snapshot.AccountFlag == PasswordAccountFlag.NeverExpires)
        {
            return new AppSemanticState(
                StatusKind: AppStatusKind.PasswordNeverExpires,
                EffectiveSeverity: PasswordStatusSeverity.Healthy,
                IsCheckingInBackground: input.IsChecking,
                IsWeekendGuardActive: false,
                PasswordChangeGate: passwordGate,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: null,
                RemainingUnit: null,
                RemainingProgress: 1.0,
                ExpirationUtc: null,
                LastFetchedUtc: input.Snapshot.FetchedAtUtc,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        if (input.Snapshot.AccountFlag == PasswordAccountFlag.MustChangeAtNextLogon)
        {
            return new AppSemanticState(
                StatusKind: AppStatusKind.MustChangeAtNextLogon,
                EffectiveSeverity: PasswordStatusSeverity.Critical,
                IsCheckingInBackground: input.IsChecking,
                IsWeekendGuardActive: false,
                PasswordChangeGate: passwordGate,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: 0,
                RemainingUnit: new RemainingDisplayUnit(RemainingUnitKind.Days, 0),
                RemainingProgress: 0.0,
                ExpirationUtc: null,
                LastFetchedUtc: input.Snapshot.FetchedAtUtc,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        if (input.Snapshot.ExpirationUtc is null)
        {
            return new AppSemanticState(
                StatusKind: AppStatusKind.ErrorRecoverable,
                EffectiveSeverity: PasswordStatusSeverity.Warning,
                IsCheckingInBackground: input.IsChecking,
                IsWeekendGuardActive: false,
                PasswordChangeGate: passwordGate,
                UpdateBanner: input.UpdateBanner,
                DaysRemaining: null,
                RemainingUnit: null,
                RemainingProgress: null,
                ExpirationUtc: null,
                LastFetchedUtc: input.Snapshot.FetchedAtUtc,
                DiagnosticCode: input.DiagnosticCode,
                AvailableUpdateVersion: input.AvailableUpdateVersion);
        }

        DateTimeOffset exp = input.Snapshot.ExpirationUtc.Value;
        int days = PasswordExpirationMath.DaysRemaining(exp, input.ReferenceUtc, input.TimeZone);
        RemainingDisplayUnit unit = PasswordExpirationMath.RemainingUnit(exp, input.ReferenceUtc, input.TimeZone);
        bool isWeekend = PasswordExpirationMath.IsWeekendExpiryWindow(exp, input.TimeZone);
        double? progress = input.Snapshot.LastSetUtc.HasValue
            ? PasswordExpirationMath.RemainingProgress(input.Snapshot.LastSetUtc.Value, exp, input.ReferenceUtc)
            : null;
        PasswordStatusSeverity severity = PasswordExpirationMath.StatusSeverity(
            exp,
            input.ReferenceUtc,
            input.WarningThresholdDays,
            input.WorkdayConfig ?? WorkdayAlertConfig.Defaults,
            input.TimeZone,
            input.Culture);

        AppStatusKind kind;
        if (input.Snapshot.Source == PasswordDataSource.OfflineCache)
        {
            kind = AppStatusKind.OfflineCache;
        }
        else if (exp <= input.ReferenceUtc)
        {
            kind = AppStatusKind.Expired;
            severity = PasswordStatusSeverity.Critical;
        }
        else
        {
            kind = severity switch
            {
                PasswordStatusSeverity.Critical => AppStatusKind.Critical,
                PasswordStatusSeverity.Warning => AppStatusKind.Warning,
                _ => AppStatusKind.Healthy
            };
        }

        return new AppSemanticState(
            StatusKind: kind,
            EffectiveSeverity: severity,
            IsCheckingInBackground: input.IsChecking,
            IsWeekendGuardActive: isWeekend,
            PasswordChangeGate: passwordGate,
            UpdateBanner: input.UpdateBanner,
            DaysRemaining: days,
            RemainingUnit: unit,
            RemainingProgress: progress,
            ExpirationUtc: exp,
            LastFetchedUtc: input.Snapshot.FetchedAtUtc,
            DiagnosticCode: input.DiagnosticCode,
            AvailableUpdateVersion: input.AvailableUpdateVersion);
    }
}
