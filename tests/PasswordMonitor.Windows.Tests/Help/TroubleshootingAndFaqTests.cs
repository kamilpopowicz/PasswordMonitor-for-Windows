using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Help;
using PasswordMonitor.Windows.Core.PasswordChange;
using PasswordMonitor.Windows.Core.State;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Help;

public sealed class TroubleshootingAndFaqTests
{
    [Fact]
    [Trait("Tier", "Unit")]
    public void DiagnosticAssessment_RoutesByPriorityAndFallsBackToGeneralFaqOnTie()
    {
        DateTimeOffset now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

        // Single finding -> direct topic
        var single = new DiagnosticAssessment([
            new DiagnosticFinding(TroubleshootingTopicId.VpnOrDomainUnreachable, now, DiagnosticCode.AdDcUnavailable)
        ]);
        Assert.Equal(TroubleshootingDestination.ForTopic(TroubleshootingTopicId.VpnOrDomainUnreachable), single.Destination);

        // Higher priority (3) beats lower priority (2)
        var mixedPriority = new DiagnosticAssessment([
            new DiagnosticFinding(TroubleshootingTopicId.UpdateNetworkOrProxyError, now, DiagnosticCode.UpdateCheckFailed),
            new DiagnosticFinding(TroubleshootingTopicId.VpnOrDomainUnreachable, now, DiagnosticCode.AdDcUnavailable)
        ]);
        Assert.Equal(TroubleshootingDestination.ForTopic(TroubleshootingTopicId.VpnOrDomainUnreachable), mixedPriority.Destination);

        // Tie at highest priority (two priority-3 topics) -> general FAQ
        var tiedHighPriority = new DiagnosticAssessment([
            new DiagnosticFinding(TroubleshootingTopicId.VpnOrDomainUnreachable, now, DiagnosticCode.AdDcUnavailable),
            new DiagnosticFinding(TroubleshootingTopicId.CredentialsExpiredOrAccountLocked, now, DiagnosticCode.PasswordAccountLocked)
        ]);
        Assert.Equal(TroubleshootingDestination.GeneralFaq, tiedHighPriority.Destination);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void TroubleshootingClassifier_MapsPasswordChangeUpdateAndAppStateCorrectly()
    {
        Assert.Equal(TroubleshootingTopicId.PostChangeWindowsSsoGuidance, TroubleshootingClassifier.TopicForPasswordChange(PasswordChangeOutcome.Success));
        Assert.Equal(TroubleshootingTopicId.PasswordPolicyViolation, TroubleshootingClassifier.TopicForPasswordChange(PasswordChangeOutcome.PolicyChangeTooSoon));
        Assert.Equal(TroubleshootingTopicId.CurrentPasswordOrCredentialsInvalid, TroubleshootingClassifier.TopicForPasswordChange(PasswordChangeOutcome.InvalidCurrentPassword));
        Assert.Equal(TroubleshootingTopicId.VpnOrDomainUnreachable, TroubleshootingClassifier.TopicForPasswordChange(PasswordChangeOutcome.DomainUnavailable));

        Assert.Equal(
            TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateVerificationFailed),
            TroubleshootingClassifier.DestinationForUpdateError(DiagnosticCode.UpdateSignatureInvalid));
        Assert.Equal(
            TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateNetworkOrProxyError),
            TroubleshootingClassifier.DestinationForUpdateError(null, "Corporate proxy timed out connecting to github.com"));
        Assert.Equal(
            TroubleshootingDestination.ForTopic(TroubleshootingTopicId.UpdateInstallFailed),
            TroubleshootingClassifier.DestinationForUpdateError(DiagnosticCode.UpdateInstallFailed));

        var entraState = new AppSemanticState(
            AppStatusKind.UnsupportedIdentity, null, false, false,
            PasswordChangeGateState.BlockedUnsupportedIdentity, UpdateBannerState.None,
            null, null, null, null, null, DiagnosticCode.AdUnsupportedEntraOnly, null);
        DiagnosticAssessment assessment = TroubleshootingClassifier.AssessAppState(entraState);
        Assert.Equal(TroubleshootingDestination.ForTopic(TroubleshootingTopicId.MachineNotJoinedToDomain), assessment.Destination);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void FaqCatalog_CoversEveryTopicAndSupportsDiacriticInsensitivePolishSearch()
    {
        foreach (TroubleshootingTopicId topic in Enum.GetValues<TroubleshootingTopicId>())
        {
            Assert.NotNull(FaqCatalog.GetArticle(topic));
        }

        // Diacritic-insensitive search including Polish ł -> l
        Assert.Equal("swieta haslo", FaqCatalog.NormalizeForSearch("Święta Hasło"));

        var fakePl = new Dictionary<string, string>
        {
            ["FaqWorkdayHolidaysTitle"] = "Jak działa przesuwanie powiadomień o weekendy i święta?",
            ["FaqWorkdayHolidaysSummary"] = "Gdy dzień przypomnienia wypada w święto, hasło przypomina się wcześniej.",
            ["FaqWorkdayHolidaysCause"] = "Kalendarz offline.",
            ["FaqWorkdayHolidaysKeywords"] = "święta hasło wigilia"
        };

        IReadOnlyList<FaqArticle> results = FaqCatalog.Filter(
            TroubleshootingCategory.General,
            "swieta haslo",
            key => fakePl.GetValueOrDefault(key, string.Empty));

        Assert.Single(results);
        Assert.Equal(TroubleshootingTopicId.WorkdayHolidayCalendar, results[0].Topic);
    }
}
