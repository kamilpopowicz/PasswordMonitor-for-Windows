using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.PasswordChange;
using Xunit;

namespace PasswordMonitor.Windows.Tests.PasswordChange;

public sealed class PasswordStrengthAndErrorMappingTests
{
    [Fact]
    [Trait("Tier", "Unit")]
    public void PasswordStrengthAnalyzer_DistinguishesWeakAndStrongAndSameAsCurrent()
    {
        PasswordStrengthAssessment empty = PasswordStrengthAnalyzer.Evaluate("");
        Assert.Equal(PasswordStrengthLevel.VeryWeak, empty.Level);

        PasswordStrengthAssessment strong = PasswordStrengthAnalyzer.Evaluate("Str0ng!Pass#2026", "OldPass!1");
        Assert.Equal(PasswordStrengthLevel.Strong, strong.Level);
        Assert.True(strong.MeetsMinimumLength);
        Assert.True(strong.DiffersFromCurrent);

        PasswordStrengthAssessment reused = PasswordStrengthAnalyzer.Evaluate("Str0ng!Pass#2026", "Str0ng!Pass#2026");
        Assert.False(reused.DiffersFromCurrent);
        Assert.Equal(PasswordStrengthLevel.VeryWeak, reused.Level);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void PasswordChangeErrorMapper_MapsWin32ErrorsToStableDiagnosticCodes()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        PasswordChangeResult invalidCurrent = PasswordChangeErrorMapper.MapWin32Status(PasswordChangeErrorMapper.ErrorInvalidPassword, null, now);
        Assert.Equal(PasswordChangeOutcome.InvalidCurrentPassword, invalidCurrent.Outcome);
        Assert.Equal(DiagnosticCode.PasswordInvalidCurrent, invalidCurrent.DiagnosticCode);

        PasswordChangeResult tooSoon = PasswordChangeErrorMapper.MapWin32Status(
            PasswordChangeErrorMapper.ErrorPasswordRestriction,
            lastPasswordSetUtc: now.AddHours(-2),
            nowUtc: now);
        Assert.Equal(PasswordChangeOutcome.PolicyChangeTooSoon, tooSoon.Outcome);
        Assert.True(tooSoon.RecentChangeHintApplicable);
        Assert.Equal(DiagnosticCode.PasswordPolicyRejected, tooSoon.DiagnosticCode);

        PasswordChangeResult locked = PasswordChangeErrorMapper.MapWin32Status(PasswordChangeErrorMapper.ErrorAccountLockedOut, null, now);
        Assert.Equal(PasswordChangeOutcome.AccountLockedOrDisabled, locked.Outcome);
        Assert.Equal(DiagnosticCode.PasswordAccountLocked, locked.DiagnosticCode);

        PasswordChangeResult dcDown = PasswordChangeErrorMapper.MapWin32Status(PasswordChangeErrorMapper.ErrorNoLogonServers, null, now);
        Assert.Equal(PasswordChangeOutcome.DomainUnavailable, dcDown.Outcome);
        Assert.Equal(DiagnosticCode.PasswordDomainUnavailable, dcDown.DiagnosticCode);
    }
}
