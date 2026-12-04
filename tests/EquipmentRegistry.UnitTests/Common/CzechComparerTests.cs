using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.UnitTests.Common;

public class CzechComparerTests
{
    [Fact]
    public void Instance_SortingNames_PutsChAfterH()
    {
        string[] names = ["Chytré hodinky", "Huawei", "HP"];

        var sorted = names.Order(CzechComparer.Instance).ToArray();

        Assert.Equal(["HP", "Huawei", "Chytré hodinky"], sorted);
    }

    [Theory]
    [InlineData("Cyklus", "Čas")]
    [InlineData("Sušička", "Šroubovák")]
    [InlineData("Zvonek", "Žehlička")]
    public void Instance_LetterWithCaron_SortsAfterBaseLetter(string first, string second)
    {
        var comparison = CzechComparer.Instance.Compare(first, second);

        Assert.True(comparison < 0, $"Expected '{first}' before '{second}'.");
    }

    [Fact]
    public void Instance_DifferentCase_ComparesAsEqual()
    {
        var comparison = CzechComparer.Instance.Compare("čtečka", "ČTEČKA");

        Assert.Equal(0, comparison);
    }
}
