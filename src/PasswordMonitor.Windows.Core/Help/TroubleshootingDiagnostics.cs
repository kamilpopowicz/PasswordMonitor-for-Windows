using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.PasswordChange;
using PasswordMonitor.Windows.Core.State;

namespace PasswordMonitor.Windows.Core.Help;

public enum TroubleshootingCategory
{
    Connectivity,
    PasswordChange,
    Notifications,
    Updates,
    General
}

public enum TroubleshootingTopicId
{
    // Connectivity
    DomainControllerDiscoveryStuck,
    VpnOrDomainUnreachable,
    MachineNotJoinedToDomain,
    CredentialsExpiredOrAccountLocked,
    StaleCacheOrInvalidData,

    // Password change
    PasswordPolicyViolation,
    CurrentPasswordOrCredentialsInvalid,
    PasswordChangeFailed,
    PostChangeWindowsSsoGuidance,

    // Notifications
    NotificationsPermissionDenied,
    BackgroundStartupDisabled,
    NotificationsSuppressedBySchedule,

    // Updates
    UpdateNetworkOrProxyError,
    UpdateVerificationFailed,
    UpdateInstallFailed,

    // General
    WorkdayHolidayCalendar,
    ExportLogsForSupport
}

public static class TroubleshootingTopicMetadata
{
    public static TroubleshootingCategory GetCategory(this TroubleshootingTopicId topic) => topic switch
    {
        TroubleshootingTopicId.DomainControllerDiscoveryStuck or
        TroubleshootingTopicId.VpnOrDomainUnreachable or
        TroubleshootingTopicId.MachineNotJoinedToDomain or
        TroubleshootingTopicId.CredentialsExpiredOrAccountLocked or
        TroubleshootingTopicId.StaleCacheOrInvalidData => TroubleshootingCategory.Connectivity,

        TroubleshootingTopicId.PasswordPolicyViolation or
        TroubleshootingTopicId.CurrentPasswordOrCredentialsInvalid or
        TroubleshootingTopicId.PasswordChangeFailed or
        TroubleshootingTopicId.PostChangeWindowsSsoGuidance => TroubleshootingCategory.PasswordChange,

        TroubleshootingTopicId.NotificationsPermissionDenied or
        TroubleshootingTopicId.BackgroundStartupDisabled or
        TroubleshootingTopicId.NotificationsSuppressedBySchedule => TroubleshootingCategory.Notifications,

        TroubleshootingTopicId.UpdateNetworkOrProxyError or
        TroubleshootingTopicId.UpdateVerificationFailed or
        TroubleshootingTopicId.UpdateInstallFailed => TroubleshootingCategory.Updates,

        _ => TroubleshootingCategory.General
    };

    public static int GetRoutingPriority(this TroubleshootingTopicId topic) => topic switch
    {
        TroubleshootingTopicId.DomainControllerDiscoveryStuck or
        TroubleshootingTopicId.VpnOrDomainUnreachable or
        TroubleshootingTopicId.MachineNotJoinedToDomain or
        TroubleshootingTopicId.CredentialsExpiredOrAccountLocked or
        TroubleshootingTopicId.StaleCacheOrInvalidData or
        TroubleshootingTopicId.PasswordPolicyViolation or
        TroubleshootingTopicId.CurrentPasswordOrCredentialsInvalid or
        TroubleshootingTopicId.PasswordChangeFailed or
        TroubleshootingTopicId.PostChangeWindowsSsoGuidance => 3,

        TroubleshootingTopicId.BackgroundStartupDisabled or
        TroubleshootingTopicId.UpdateNetworkOrProxyError or
        TroubleshootingTopicId.UpdateVerificationFailed or
        TroubleshootingTopicId.UpdateInstallFailed => 2,

        _ => 1
    };
}

public sealed record DiagnosticFinding(
    TroubleshootingTopicId Topic,
    DateTimeOffset DetectedAtUtc,
    string? TechnicalCode = null);

public sealed record TroubleshootingDestination(
    TroubleshootingTopicId? Topic)
{
    public bool IsGeneralFaq => !Topic.HasValue;
    public static TroubleshootingDestination GeneralFaq { get; } = new((TroubleshootingTopicId?)null);
    public static TroubleshootingDestination ForTopic(TroubleshootingTopicId topic) => new(topic);
}

public sealed record DiagnosticAssessment(IReadOnlyList<DiagnosticFinding> Findings)
{
    public static DiagnosticAssessment Healthy { get; } = new(Array.Empty<DiagnosticFinding>());

    public bool HasIssues => Findings.Count > 0;

    public IReadOnlyList<TroubleshootingTopicId> UniqueTopics
    {
        get
        {
            var seen = new HashSet<TroubleshootingTopicId>();
            var list = new List<TroubleshootingTopicId>();
            foreach (DiagnosticFinding finding in Findings)
            {
                if (seen.Add(finding.Topic))
                {
                    list.Add(finding.Topic);
                }
            }

            return list;
        }
    }

    public TroubleshootingTopicId? PrimaryTopic
    {
        get
        {
            IReadOnlyList<TroubleshootingTopicId> topics = UniqueTopics;
            if (topics.Count == 0)
            {
                return null;
            }

            if (topics.Count == 1)
            {
                return topics[0];
            }

            int highestPriority = topics.Max(t => t.GetRoutingPriority());
            List<TroubleshootingTopicId> top = topics.Where(t => t.GetRoutingPriority() == highestPriority).ToList();
            return top.Count == 1 ? top[0] : null;
        }
    }

    public TroubleshootingDestination? Destination
    {
        get
        {
            if (!HasIssues)
            {
                return null;
            }

            return PrimaryTopic is TroubleshootingTopicId primary
                ? TroubleshootingDestination.ForTopic(primary)
                : TroubleshootingDestination.GeneralFaq;
        }
    }

    public static DiagnosticAssessment Merge(IEnumerable<DiagnosticAssessment> assessments)
    {
        ArgumentNullException.ThrowIfNull(assessments);
        var seen = new HashSet<TroubleshootingTopicId>();
        var merged = new List<DiagnosticFinding>();
        foreach (DiagnosticAssessment assessment in assessments)
        {
            foreach (DiagnosticFinding finding in assessment.Findings)
            {
                if (seen.Add(finding.Topic))
                {
                    merged.Add(finding);
                }
            }
        }

        return new DiagnosticAssessment(merged);
    }
}

public static class TroubleshootingClassifier
{
    private static readonly string[] VerificationKeywords =
    [
        "signature", "checksum", "sha256", "sha-256", "manifest", "downgrade", "verification", "publisher"
    ];

    private static readonly string[] InstallKeywords =
    [
        "permission", "install", "msix", "package", "minimumwindows"
    ];

    private static readonly string[] NetworkKeywords =
    [
        "network", "offline", "internet", "timed out", "timeout", "github", "proxy", "host", "dns", "connection", "ssl", "tls", "http"
    ];

    public static TroubleshootingTopicId TopicForPasswordChange(PasswordChangeOutcome outcome) => outcome switch
    {
        PasswordChangeOutcome.Success => TroubleshootingTopicId.PostChangeWindowsSsoGuidance,
        PasswordChangeOutcome.PolicyTooShort or
        PasswordChangeOutcome.PolicyTooLong or
        PasswordChangeOutcome.PolicyMissingLetter or
        PasswordChangeOutcome.PolicyMissingDigit or
        PasswordChangeOutcome.PolicyChangeTooSoon or
        PasswordChangeOutcome.PolicyHistoryOrComplexityRejected => TroubleshootingTopicId.PasswordPolicyViolation,
        PasswordChangeOutcome.InvalidCurrentPassword or
        PasswordChangeOutcome.NotAuthorized => TroubleshootingTopicId.CurrentPasswordOrCredentialsInvalid,
        PasswordChangeOutcome.AccountLockedOrDisabled => TroubleshootingTopicId.CredentialsExpiredOrAccountLocked,
        PasswordChangeOutcome.DomainUnavailable => TroubleshootingTopicId.VpnOrDomainUnreachable,
        _ => TroubleshootingTopicId.PasswordChangeFailed
    };

    public static TroubleshootingDestination DestinationForUpdateError(string? diagnosticCode, string? message = null)
    {
        if (!string.IsNullOrWhiteSpace(diagnosticCode))
        {
            switch (diagnosticCode.Trim().ToUpperInvariant())
            {
                case DiagnosticCode.UpdateSignatureInvalid:
                case DiagnosticCode.UpdateHashMismatch:
                case DiagnosticCode.UpdateDowngradeRejected:
                    return TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateVerificationFailed);
                case DiagnosticCode.UpdateInstallFailed:
                    return TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateInstallFailed);
                case DiagnosticCode.UpdateCheckFailed:
                    return TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateNetworkOrProxyError);
            }
        }

        string normalized = message?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalized.Length == 0)
        {
            return TroubleshootingDestination.GeneralFaq;
        }

        if (VerificationKeywords.Any(k => normalized.Contains(k, StringComparison.Ordinal)))
        {
            return TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateVerificationFailed);
        }

        if (InstallKeywords.Any(k => normalized.Contains(k, StringComparison.Ordinal)))
        {
            return TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateInstallFailed);
        }

        if (NetworkKeywords.Any(k => normalized.Contains(k, StringComparison.Ordinal)))
        {
            return TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateNetworkOrProxyError);
        }

        return TroubleshootingDestination.GeneralFaq;
    }

    public static DiagnosticAssessment AssessAppState(AppSemanticState state, DateTimeOffset? nowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        DateTimeOffset ts = nowUtc ?? DateTimeOffset.UtcNow;
        var findings = new List<DiagnosticFinding>();

        switch (state.StatusKind)
        {
            case AppStatusKind.NoDomain:
            case AppStatusKind.UnsupportedIdentity:
                findings.Add(new DiagnosticFinding(TroubleshootingTopicId.MachineNotJoinedToDomain, ts, state.DiagnosticCode));
                break;
            case AppStatusKind.VpnRequiredOrDcUnavailable:
                findings.Add(new DiagnosticFinding(TroubleshootingTopicId.VpnOrDomainUnreachable, ts, state.DiagnosticCode));
                break;
            case AppStatusKind.OfflineCache:
                findings.Add(new DiagnosticFinding(TroubleshootingTopicId.StaleCacheOrInvalidData, ts, state.DiagnosticCode));
                break;
            case AppStatusKind.Expired:
            case AppStatusKind.MustChangeAtNextLogon:
                findings.Add(new DiagnosticFinding(TroubleshootingTopicId.CredentialsExpiredOrAccountLocked, ts, state.DiagnosticCode));
                break;
            case AppStatusKind.ErrorRecoverable:
            case AppStatusKind.ErrorFatal:
                findings.Add(new DiagnosticFinding(
                    state.DiagnosticCode == DiagnosticCode.AdTimeout
                        ? TroubleshootingTopicId.DomainControllerDiscoveryStuck
                        : TroubleshootingTopicId.VpnOrDomainUnreachable,
                    ts,
                    state.DiagnosticCode));
                break;
        }

        if (state.UpdateBanner == UpdateBannerState.BackgroundError)
        {
            TroubleshootingDestination updateDest = DestinationForUpdateError(state.DiagnosticCode);
            if (updateDest.Topic.HasValue)
            {
                findings.Add(new DiagnosticFinding(updateDest.Topic.Value, ts, state.DiagnosticCode));
            }
        }

        return new DiagnosticAssessment(findings);
    }
}
