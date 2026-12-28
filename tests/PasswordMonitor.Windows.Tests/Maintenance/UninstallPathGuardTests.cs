using PasswordMonitor.Windows.Core.Maintenance;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Maintenance;

public sealed class UninstallPathGuardTests
{
    [Fact]
    [Trait("Tier", "SecurityNegative")]
    public void IsSafeUninstallInstallDirectory_AllowsOnlyDedicatedProgramsPasswordMonitorFolder()
    {
        string programsRoot = Path.Combine(Path.GetTempPath(), "pm-test-programs");
        string validInstallDir = Path.Combine(programsRoot, "PasswordMonitor");

        Assert.True(UninstallPathGuard.IsSafeUninstallInstallDirectory(validInstallDir, programsRoot));
        Assert.False(UninstallPathGuard.IsSafeUninstallInstallDirectory(programsRoot, programsRoot));
        Assert.False(UninstallPathGuard.IsSafeUninstallInstallDirectory(Path.Combine(programsRoot, "OtherApp"), programsRoot));
        Assert.False(UninstallPathGuard.IsSafeUninstallInstallDirectory(Path.Combine(programsRoot, "PasswordMonitor", ".."), programsRoot));
        Assert.False(UninstallPathGuard.IsSafeUninstallInstallDirectory(Path.GetTempPath(), programsRoot));
        Assert.False(UninstallPathGuard.IsSafeUninstallInstallDirectory(string.Empty, programsRoot));
    }

    [Fact]
    [Trait("Tier", "SecurityNegative")]
    public void HasUnsafeShellCharacters_RejectsMetacharacters()
    {
        Assert.False(UninstallPathGuard.HasUnsafeShellCharacters(@"C:\Users\j.doe\AppData\Local\Programs\PasswordMonitor"));
        Assert.True(UninstallPathGuard.HasUnsafeShellCharacters(@"C:\Users\a&calc\PasswordMonitor"));
        Assert.True(UninstallPathGuard.HasUnsafeShellCharacters(@"C:\Users\a""b\PasswordMonitor"));
        Assert.True(UninstallPathGuard.HasUnsafeShellCharacters(@"C:\Users\%TEMP%\PasswordMonitor"));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void IsSafeAppOwnedSubpath_EnforcesRootBoundary()
    {
        string root = Path.Combine(Path.GetTempPath(), "pm-appdata");
        Assert.True(UninstallPathGuard.IsSafeAppOwnedSubpath(root, Path.Combine(root, "Logs")));
        Assert.False(UninstallPathGuard.IsSafeAppOwnedSubpath(root, Path.Combine(root, "..", "Other")));
    }
}
