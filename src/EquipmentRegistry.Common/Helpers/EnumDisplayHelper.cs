using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// Czech labels of enum values shown to users.
/// </summary>
public static class EnumDisplayHelper
{
    /// <summary>
    /// Returns the Czech label of a status.
    /// </summary>
    /// <param name="status">The status.</param>
    /// <returns>The label, e.g. "Skladem".</returns>
    public static string GetStatusLabel(EquipmentStatus status)
    {
        var label = status switch
        {
            EquipmentStatus.InStock => "Skladem",
            EquipmentStatus.Assigned => "Přiděleno",
            EquipmentStatus.InRepair => "V opravě",
            EquipmentStatus.Retired => "Vyřazeno",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown equipment status.")
        };
        return label;
    }
}
