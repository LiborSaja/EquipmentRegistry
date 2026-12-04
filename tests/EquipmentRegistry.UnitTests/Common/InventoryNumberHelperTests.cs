using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.UnitTests.Common;

public class InventoryNumberHelperTests
{
    [Theory]
    [InlineData("INV-0000", true)]
    [InlineData("INV-0042", true)]
    [InlineData("INV-9999", true)]
    [InlineData("INV-42", false)]
    [InlineData("inv-0042", false)]
    [InlineData("INV-00420", false)]
    [InlineData(" INV-0042", false)]
    [InlineData("INV-٠٠٤٢", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidFormat_Value_ReturnsExpectedResult(string? inventoryNumber, bool expected)
    {
        var isValid = InventoryNumberHelper.IsValidFormat(inventoryNumber);

        Assert.Equal(expected, isValid);
    }

    [Theory]
    [InlineData("  INV-0042 ", "INV-0042")]
    [InlineData("inv-0042", "inv-0042")]
    [InlineData(null, "")]
    public void Normalize_Value_ReturnsTrimmedValue(string? inventoryNumber, string expected)
    {
        var normalized = InventoryNumberHelper.Normalize(inventoryNumber);

        Assert.Equal(expected, normalized);
    }
}
