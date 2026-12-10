using PasswordMonitor.Windows.Core;
using Xunit;

namespace PasswordMonitor.Windows.Tests;

public sealed class CoreBootstrapTests
{
    [Theory]
    [Trait("Tier", "Unit")]
    [InlineData("0.0.1", ReleaseChannel.PreProduction)]
    [InlineData("0.9.5", ReleaseChannel.PreProduction)]
    [InlineData("1.0.0-rc.1", ReleaseChannel.PreProduction)]
    [InlineData("v1.0.0", ReleaseChannel.Stable)]
    [InlineData("1.0.0", ReleaseChannel.Stable)]
    [InlineData("2.1.3", ReleaseChannel.Stable)]
    [InlineData("", ReleaseChannel.PreProduction)]
    public void DetermineChannel_ClassifiesPreProdAndStableVersions(string version, ReleaseChannel expected)
    {
        Assert.Equal(expected, AppMetadata.DetermineChannel(version));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void CoreAssembly_DoesNotReferenceWinUiOrWindowsSdk()
    {
        string[] referencedNames = typeof(AppMetadata).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedNames, name => name.StartsWith("Microsoft.WinUI", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("Microsoft.WindowsAppSDK", StringComparison.OrdinalIgnoreCase));
    }
}
