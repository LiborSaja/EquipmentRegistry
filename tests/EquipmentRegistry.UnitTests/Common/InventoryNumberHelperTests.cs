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

    [Theory]
    [InlineData("INV-0000", 0)]
    [InlineData("INV-0042", 42)]
    [InlineData("INV-9999", 9999)]
    public void TryParseNumber_ValidFormat_ReturnsNumber(string inventoryNumber, int expected)
    {
        var isParsed = InventoryNumberHelper.TryParseNumber(inventoryNumber, out var number);

        Assert.True(isParsed);
        Assert.Equal(expected, number);
    }

    [Theory]
    [InlineData("INV-42")]
    [InlineData("INV-99999")]
    [InlineData("inv-0042")]
    [InlineData("")]
    [InlineData(null)]
    public void TryParseNumber_InvalidFormat_ReturnsFalse(string? inventoryNumber)
    {
        var isParsed = InventoryNumberHelper.TryParseNumber(inventoryNumber, out var number);

        Assert.False(isParsed);
        Assert.Equal(0, number);
    }

    [Theory]
    [InlineData(0, "INV-0000")]
    [InlineData(1, "INV-0001")]
    [InlineData(901, "INV-0901")]
    [InlineData(9999, "INV-9999")]
    public void Format_NumberInRange_ReturnsInventoryNumberWithFourDigits(int number, string expected)
    {
        var inventoryNumber = InventoryNumberHelper.Format(number);

        Assert.Equal(expected, inventoryNumber);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10000)]
    public void Format_NumberOutOfRange_Throws(int number)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InventoryNumberHelper.Format(number));
    }
}
