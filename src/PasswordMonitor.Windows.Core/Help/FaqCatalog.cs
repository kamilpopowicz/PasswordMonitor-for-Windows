using System.Globalization;
using System.Text;

namespace PasswordMonitor.Windows.Core.Help;

public enum FaqQuickActionKind
{
    OpenWindowsNotificationSettings,
    OpenWindowsSignInSettings,
    OpenWindowsStartupSettings,
    OpenAppSettings,
    OpenLogs,
    CheckPasswordNow
}

public sealed record FaqCommandSnippet(
    string Id,
    string Command,
    string ExplanationKey,
    string SafetyNoteKey,
    string FollowUpKey);

public sealed record FaqArticle(
    TroubleshootingTopicId Topic,
    string TitleKey,
    string SummaryKey,
    string CauseKey,
    IReadOnlyList<string> StepKeys,
    string KeywordsKey,
    FaqCommandSnippet? CommandSnippet,
    IReadOnlyList<FaqQuickActionKind> QuickActions)
{
    public TroubleshootingCategory Category => Topic.GetCategory();
}

/// <summary>
/// Windows-native FAQ and troubleshooting catalog with diacritic-insensitive multi-term search.
/// </summary>
public static class FaqCatalog
{
    public static IReadOnlyList<TroubleshootingCategory> AllCategories { get; } =
    [
        TroubleshootingCategory.Connectivity,
        TroubleshootingCategory.PasswordChange,
        TroubleshootingCategory.Notifications,
        TroubleshootingCategory.Updates,
        TroubleshootingCategory.General
    ];

    public static IReadOnlyList<FaqArticle> Articles { get; } =
    [
        new(
            TroubleshootingTopicId.DomainControllerDiscoveryStuck,
            "FaqDcStuckTitle",
            "FaqDcStuckSummary",
            "FaqDcStuckCause",
            ["FaqDcStuckStep1", "FaqDcStuckStep2", "FaqDcStuckStep3"],
            "FaqDcStuckKeywords",
            new FaqCommandSnippet(
                "nltest-dsgetdc",
                "nltest /dsgetdc:%USERDNSDOMAIN%",
                "FaqDcStuckCmdExplanation",
                "FaqDcStuckCmdSafety",
                "FaqDcStuckCmdFollowUp"),
            [FaqQuickActionKind.CheckPasswordNow, FaqQuickActionKind.OpenLogs]),

        new(
            TroubleshootingTopicId.VpnOrDomainUnreachable,
            "FaqVpnUnreachableTitle",
            "FaqVpnUnreachableSummary",
            "FaqVpnUnreachableCause",
            ["FaqVpnUnreachableStep1", "FaqVpnUnreachableStep2", "FaqVpnUnreachableStep3"],
            "FaqVpnUnreachableKeywords",
            null,
            [FaqQuickActionKind.CheckPasswordNow]),

        new(
            TroubleshootingTopicId.MachineNotJoinedToDomain,
            "FaqNotJoinedTitle",
            "FaqNotJoinedSummary",
            "FaqNotJoinedCause",
            ["FaqNotJoinedStep1", "FaqNotJoinedStep2", "FaqNotJoinedStep3"],
            "FaqNotJoinedKeywords",
            new FaqCommandSnippet(
                "dsregcmd-status",
                "dsregcmd /status",
                "FaqNotJoinedCmdExplanation",
                "FaqNotJoinedCmdSafety",
                "FaqNotJoinedCmdFollowUp"),
            [FaqQuickActionKind.OpenLogs]),

        new(
            TroubleshootingTopicId.CredentialsExpiredOrAccountLocked,
            "FaqCredsExpiredTitle",
            "FaqCredsExpiredSummary",
            "FaqCredsExpiredCause",
            ["FaqCredsExpiredStep1", "FaqCredsExpiredStep2", "FaqCredsExpiredStep3"],
            "FaqCredsExpiredKeywords",
            null,
            [FaqQuickActionKind.OpenWindowsSignInSettings]),

        new(
            TroubleshootingTopicId.StaleCacheOrInvalidData,
            "FaqStaleCacheTitle",
            "FaqStaleCacheSummary",
            "FaqStaleCacheCause",
            ["FaqStaleCacheStep1", "FaqStaleCacheStep2", "FaqStaleCacheStep3"],
            "FaqStaleCacheKeywords",
            null,
            [FaqQuickActionKind.CheckPasswordNow, FaqQuickActionKind.OpenLogs]),

        new(
            TroubleshootingTopicId.PasswordPolicyViolation,
            "FaqPwdPolicyTitle",
            "FaqPwdPolicySummary",
            "FaqPwdPolicyCause",
            ["FaqPwdPolicyStep1", "FaqPwdPolicyStep2", "FaqPwdPolicyStep3"],
            "FaqPwdPolicyKeywords",
            null,
            []),

        new(
            TroubleshootingTopicId.CurrentPasswordOrCredentialsInvalid,
            "FaqPwdCurrentInvalidTitle",
            "FaqPwdCurrentInvalidSummary",
            "FaqPwdCurrentInvalidCause",
            ["FaqPwdCurrentInvalidStep1", "FaqPwdCurrentInvalidStep2", "FaqPwdCurrentInvalidStep3"],
            "FaqPwdCurrentInvalidKeywords",
            null,
            [FaqQuickActionKind.OpenWindowsSignInSettings]),

        new(
            TroubleshootingTopicId.PasswordChangeFailed,
            "FaqPwdChangeFailedTitle",
            "FaqPwdChangeFailedSummary",
            "FaqPwdChangeFailedCause",
            ["FaqPwdChangeFailedStep1", "FaqPwdChangeFailedStep2", "FaqPwdChangeFailedStep3"],
            "FaqPwdChangeFailedKeywords",
            null,
            [FaqQuickActionKind.OpenWindowsSignInSettings, FaqQuickActionKind.OpenLogs]),

        new(
            TroubleshootingTopicId.PostChangeWindowsSsoGuidance,
            "FaqPostChangeSsoTitle",
            "FaqPostChangeSsoSummary",
            "FaqPostChangeSsoCause",
            ["FaqPostChangeSsoStep1", "FaqPostChangeSsoStep2", "FaqPostChangeSsoStep3"],
            "FaqPostChangeSsoKeywords",
            null,
            [FaqQuickActionKind.OpenWindowsSignInSettings]),

        new(
            TroubleshootingTopicId.NotificationsPermissionDenied,
            "FaqNotifPermissionTitle",
            "FaqNotifPermissionSummary",
            "FaqNotifPermissionCause",
            ["FaqNotifPermissionStep1", "FaqNotifPermissionStep2", "FaqNotifPermissionStep3"],
            "FaqNotifPermissionKeywords",
            null,
            [FaqQuickActionKind.OpenWindowsNotificationSettings]),

        new(
            TroubleshootingTopicId.BackgroundStartupDisabled,
            "FaqStartupDisabledTitle",
            "FaqStartupDisabledSummary",
            "FaqStartupDisabledCause",
            ["FaqStartupDisabledStep1", "FaqStartupDisabledStep2", "FaqStartupDisabledStep3"],
            "FaqStartupDisabledKeywords",
            null,
            [FaqQuickActionKind.OpenAppSettings, FaqQuickActionKind.OpenWindowsStartupSettings]),

        new(
            TroubleshootingTopicId.NotificationsSuppressedBySchedule,
            "FaqNotifScheduleTitle",
            "FaqNotifScheduleSummary",
            "FaqNotifScheduleCause",
            ["FaqNotifScheduleStep1", "FaqNotifScheduleStep2", "FaqNotifScheduleStep3"],
            "FaqNotifScheduleKeywords",
            null,
            [FaqQuickActionKind.OpenAppSettings]),

        new(
            TroubleshootingTopicId.UpdateNetworkOrProxyError,
            "FaqUpdateNetworkTitle",
            "FaqUpdateNetworkSummary",
            "FaqUpdateNetworkCause",
            ["FaqUpdateNetworkStep1", "FaqUpdateNetworkStep2", "FaqUpdateNetworkStep3"],
            "FaqUpdateNetworkKeywords",
            null,
            [FaqQuickActionKind.OpenLogs]),

        new(
            TroubleshootingTopicId.UpdateVerificationFailed,
            "FaqUpdateVerificationTitle",
            "FaqUpdateVerificationSummary",
            "FaqUpdateVerificationCause",
            ["FaqUpdateVerificationStep1", "FaqUpdateVerificationStep2", "FaqUpdateVerificationStep3"],
            "FaqUpdateVerificationKeywords",
            null,
            [FaqQuickActionKind.OpenLogs]),

        new(
            TroubleshootingTopicId.UpdateInstallFailed,
            "FaqUpdateInstallTitle",
            "FaqUpdateInstallSummary",
            "FaqUpdateInstallCause",
            ["FaqUpdateInstallStep1", "FaqUpdateInstallStep2", "FaqUpdateInstallStep3"],
            "FaqUpdateInstallKeywords",
            null,
            [FaqQuickActionKind.OpenLogs]),

        new(
            TroubleshootingTopicId.WorkdayHolidayCalendar,
            "FaqWorkdayHolidaysTitle",
            "FaqWorkdayHolidaysSummary",
            "FaqWorkdayHolidaysCause",
            ["FaqWorkdayHolidaysStep1", "FaqWorkdayHolidaysStep2", "FaqWorkdayHolidaysStep3"],
            "FaqWorkdayHolidaysKeywords",
            null,
            [FaqQuickActionKind.OpenAppSettings]),

        new(
            TroubleshootingTopicId.ExportLogsForSupport,
            "FaqExportLogsTitle",
            "FaqExportLogsSummary",
            "FaqExportLogsCause",
            ["FaqExportLogsStep1", "FaqExportLogsStep2", "FaqExportLogsStep3"],
            "FaqExportLogsKeywords",
            null,
            [FaqQuickActionKind.OpenLogs])
    ];

    public static FaqArticle? GetArticle(TroubleshootingTopicId topic)
        => Articles.FirstOrDefault(a => a.Topic == topic);

    public static IReadOnlyList<FaqArticle> Filter(
        TroubleshootingCategory? category,
        string? query,
        Func<string, string> localize)
    {
        ArgumentNullException.ThrowIfNull(localize);

        IEnumerable<FaqArticle> baseList = category.HasValue
            ? Articles.Where(a => a.Category == category.Value)
            : Articles;

        string trimmed = query?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return baseList.ToList();
        }

        string[] terms = NormalizeForSearch(trimmed)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (terms.Length == 0)
        {
            return baseList.ToList();
        }

        var matches = new List<FaqArticle>();
        foreach (FaqArticle article in baseList)
        {
            string searchable = NormalizeForSearch(string.Join(
                ' ',
                localize(article.TitleKey),
                localize(article.SummaryKey),
                localize(article.CauseKey),
                localize(article.KeywordsKey),
                article.CommandSnippet?.Command ?? string.Empty));

            if (terms.All(term => searchable.Contains(term, StringComparison.Ordinal)))
            {
                matches.Add(article);
            }
        }

        return matches;
    }

    public static string NormalizeForSearch(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        // Normalize Polish ł/Ł explicitly because FormD does not decompose U+0142/U+0141.
        string replaced = input.Replace('ł', 'l').Replace('Ł', 'L');
        string decomposed = replaced.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }

        return sb.ToString();
    }
}
