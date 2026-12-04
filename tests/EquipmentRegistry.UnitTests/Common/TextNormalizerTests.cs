using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.UnitTests.Common;

public class TextNormalizerTests
{
    [Fact]
    public void ToSearchKey_CzechText_RemovesDiacriticsAndLowersCase()
    {
        var searchKey = TextNormalizer.ToSearchKey("Čtečka čárových kódů");

        Assert.Equal("ctecka carovych kodu", searchKey);
    }

    [Fact]
    public void ToSearchKey_SearchWithoutDiacritics_MatchesTextWithDiacritics()
    {
        var textKey = TextNormalizer.ToSearchKey("Čtečka čárových kódů");
        var searchKey = TextNormalizer.ToSearchKey("CTECKA");

        Assert.Contains(searchKey, textKey);
    }

    [Fact]
    public void ToSearchKey_Null_ReturnsEmptyString()
    {
        var searchKey = TextNormalizer.ToSearchKey(null);

        Assert.Equal(string.Empty, searchKey);
    }

    [Fact]
    public void RemoveDiacritics_AllCzechLetters_ReturnsBaseLetters()
    {
        var result = TextNormalizer.RemoveDiacritics("áčďéěíňóřšťúůýž ÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ");

        Assert.Equal("acdeeinorstuuyz ACDEEINORSTUUYZ", result);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  Jana Nováková ", "Jana Nováková")]
    public void TrimToNull_Text_ReturnsTrimmedTextOrNull(string? text, string? expected)
    {
        var result = TextNormalizer.TrimToNull(text);

        Assert.Equal(expected, result);
    }
}
