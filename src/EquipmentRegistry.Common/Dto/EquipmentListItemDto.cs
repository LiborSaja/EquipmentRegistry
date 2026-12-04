using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// One row of the equipment table.
/// </summary>
public class EquipmentListItemDto
{
    /// <summary>
    /// Identifier of the record.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Inventory number in the format INV-0000.
    /// </summary>
    public string InventoryNumber { get; set; } = string.Empty;

    /// <summary>
    /// Name of the equipment.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Identifier of the category.
    /// </summary>
    public Guid CategoryId { get; set; }

    /// <summary>
    /// Displayed name of the category.
    /// </summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>
    /// Current status of the equipment.
    /// </summary>
    public EquipmentStatus Status { get; set; }

    /// <summary>
    /// Name of the employee the equipment is assigned to; null unless the status is Assigned.
    /// </summary>
    public string? AssignedTo { get; set; }

    /// <summary>
    /// True when the record is cancelled (soft deleted).
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Version of the record, sent back by the client when cancelling or restoring it.
    /// </summary>
    public int Version { get; set; }
}
