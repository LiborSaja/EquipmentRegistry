using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// Checks and formats prices in CZK.
/// </summary>
public static class MoneyHelper
{
    /// <summary>
    /// Checks that the price has at most two decimal places (4567.89 is valid, 1.234 is not).
    /// </summary>
    /// <param name="price">The price to check.</param>
    /// <returns>True when the price has at most two decimal places.</returns>
    public static bool HasAtMostTwoDecimals(decimal price)
    {
        var rounded = decimal.Round(price, EquipmentLimits.PriceMaxDecimals);
        var hasAtMostTwoDecimals = rounded == price;
        return hasAtMostTwoDecimals;
    }

    /// <summary>
    /// Formats the price with a decimal comma and two decimal places without a thousands separator
    /// (4567.89 → "4567,89"), which Czech Excel reads as a number.
    /// </summary>
    /// <param name="price">The price to format.</param>
    /// <returns>The formatted price.</returns>
    public static string FormatCzech(decimal price)
    {
        var formatted = price.ToString("F2", CzechCulture.Culture);
        return formatted;
    }
}
