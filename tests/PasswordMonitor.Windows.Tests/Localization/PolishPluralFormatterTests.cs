using PasswordMonitor.Windows.Core.Localization;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Localization;

public sealed class PolishPluralFormatterTests
{
    [Theory]
    [Trait("Tier", "Unit")]
    [InlineData(0, PluralCategory.Many)]
    [InlineData(1, PluralCategory.One)]
    [InlineData(2, PluralCategory.Few)]
    [InlineData(3, PluralCategory.Few)]
    [InlineData(4, PluralCategory.Few)]
    [InlineData(5, PluralCategory.Many)]
    [InlineData(11, PluralCategory.Many)]
    [InlineData(12, PluralCategory.Many)]
    [InlineData(13, PluralCategory.Many)]
    [InlineData(14, PluralCategory.Many)]
    [InlineData(21, PluralCategory.Many)]
    [InlineData(22, PluralCategory.Few)]
    [InlineData(24, PluralCategory.Few)]
    [InlineData(25, PluralCategory.Many)]
    public void GetPolishCategory_FollowsCldrCardinalRules(int count, PluralCategory expected)
    {
        Assert.Equal(expected, PolishPluralFormatter.GetPolishCategory(count));
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void SelectForm_FormatsPolishAndEnglishCorrectly()
    {
        Assert.Equal("{0} dzień", PolishPluralFormatter.SelectForm(1, true, "{0} dzień", "{0} dni", "{0} dni"));
        Assert.Equal("{0} godziny", PolishPluralFormatter.SelectForm(3, true, "{0} godzina", "{0} godziny", "{0} godzin"));
        Assert.Equal("{0} godzin", PolishPluralFormatter.SelectForm(12, true, "{0} godzina", "{0} godziny", "{0} godzin"));
        Assert.Equal("{0} day", PolishPluralFormatter.SelectForm(1, false, "{0} day", "{0} days", "{0} days"));
        Assert.Equal("{0} days", PolishPluralFormatter.SelectForm(2, false, "{0} day", "{0} days", "{0} days"));
    }
}
