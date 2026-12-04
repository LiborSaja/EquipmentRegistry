using System.Text.RegularExpressions;
using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// Normalizes and checks inventory numbers in the format INV-0000.
/// </summary>
public static class InventoryNumberHelper
{
    private static readonly Regex InventoryNumberRegex = new(EquipmentLimits.InventoryNumberPattern);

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
    public static bool IsValidFormat(string? inventoryNumber)
    {
        if (inventoryNumber is null)
        {
            return false;
        }

        var isValid = InventoryNumberRegex.IsMatch(inventoryNumber);
        return isValid;
    }
}
