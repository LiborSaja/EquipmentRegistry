using System.Globalization;
using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.UnitTests.Common;

public class MoneyHelperTests
{
    [Theory]
    [InlineData("0", true)]
    [InlineData("4567.89", true)]
    [InlineData("4567.8", true)]
    [InlineData("1.230", true)]
    [InlineData("1.234", false)]
    [InlineData("0.001", false)]
    public void HasAtMostTwoDecimals_Price_ReturnsExpectedResult(string price, bool expected)
    {
        var value = decimal.Parse(price, CultureInfo.InvariantCulture);

        var result = MoneyHelper.HasAtMostTwoDecimals(value);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("4567.89", "4567,89")]
    [InlineData("0", "0,00")]
    [InlineData("32990", "32990,00")]
    public void FormatCzech_Price_UsesDecimalCommaWithoutThousandsSeparator(string price, string expected)
    {
        var value = decimal.Parse(price, CultureInfo.InvariantCulture);

        var formatted = MoneyHelper.FormatCzech(value);

        Assert.Equal(expected, formatted);
    }
}
