using PasswordMonitor.Windows.Core.Updates;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Updates;

public sealed class UpdateSigningKeysTests
{
    [Fact]
    [Trait("Tier", "Unit")]
    public void PinnedPublicKeys_ContainsValid32ByteEd25519KeyAndCreatesContext()
    {
        Assert.True(UpdateSigningKeys.PinnedPublicKeys.TryGetValue(UpdateSigningKeys.ActiveSigningKeyId, out byte[]? key));
        Assert.NotNull(key);
        Assert.Equal(32, key.Length);

        ManifestVerificationContext preCtx = UpdateSigningKeys.CreateVerificationContext("0.9.2-rc.1", new Version(10, 0, 22631, 0));
        Assert.True(preCtx.AllowPreReleases);
        Assert.Equal(UpdateSigningKeys.DefaultAssetName, preCtx.ExpectedAssetName);

        ManifestVerificationContext prodCtx = UpdateSigningKeys.CreateVerificationContext("1.0.0", new Version(10, 0, 22631, 0));
        Assert.False(prodCtx.AllowPreReleases);
    }
}
