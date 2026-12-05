namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// Suggested inventory number for a new record.
/// </summary>
public class NextInventoryNumberDto
{
    /// <summary>
    /// The highest existing inventory number (including cancelled records) plus one, e.g. INV-0041;
    /// null when INV-9999 is already used and no higher number exists.
    /// </summary>
    public string? InventoryNumber { get; set; }
}
