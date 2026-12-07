using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// Normalizes, checks, parses and formats inventory numbers in the format INV-0000.
/// </summary>
public static partial class InventoryNumberHelper
{
    private const string Prefix = "INV-";

    [GeneratedRegex(EquipmentLimits.InventoryNumberPattern)]
    private static partial Regex InventoryNumberRegex { get; }

    /// <summary>
    /// Removes leading and trailing whitespace; the letters keep their case, so "inv-0042" stays invalid.
    /// </summary>
    /// <param name="inventoryNumber">The entered inventory number.</param>
    /// <returns>The trimmed inventory number; an empty string for null.</returns>
    public static string Normalize(string? inventoryNumber)
    {
        var normalized = inventoryNumber?.Trim() ?? string.Empty;
        return normalized;
    }

    /// <summary>
    /// Checks the format INV-0000 (exactly four digits).
    /// </summary>
    /// <param name="inventoryNumber">The inventory number, already normalized.</param>
    /// <returns>True when the format is valid.</returns>
    public static bool IsValidFormat([NotNullWhen(true)] string? inventoryNumber)
    {
        if (inventoryNumber is null)
        {
            return false;
        }

        var isValid = InventoryNumberRegex.IsMatch(inventoryNumber);
        return isValid;
    }

    /// <summary>
    /// Reads the number part of an inventory number, e.g. 42 from INV-0042.
    /// </summary>
    /// <param name="inventoryNumber">The inventory number, already normalized.</param>
    /// <param name="number">The number part; 0 when the format is invalid.</param>
    /// <returns>True when the format is valid and the number was read.</returns>
    public static bool TryParseNumber(string? inventoryNumber, out int number)
    {
        number = 0;
        if (!IsValidFormat(inventoryNumber))
        {
            return false;
        }

        number = int.Parse(inventoryNumber[Prefix.Length..], CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>
    /// Formats a number as an inventory number, e.g. 42 as INV-0042.
    /// </summary>
    /// <param name="number">The number, from 0 to <see cref="EquipmentLimits.MaxInventoryNumber"/>.</param>
    /// <returns>The inventory number.</returns>
    public static string Format(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(number);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, EquipmentLimits.MaxInventoryNumber);

        var inventoryNumber = Prefix + number.ToString("D4", CultureInfo.InvariantCulture);
        return inventoryNumber;
    }
}
