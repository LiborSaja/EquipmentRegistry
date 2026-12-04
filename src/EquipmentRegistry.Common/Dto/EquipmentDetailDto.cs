using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// Full equipment record shown in the popup.
/// </summary>
public class EquipmentDetailDto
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
    /// Current status of the equipment.
    /// </summary>
    public EquipmentStatus Status { get; set; }

    /// <summary>
    /// Name of the employee the equipment is assigned to; null unless the status is Assigned.
    /// </summary>
    public string? AssignedTo { get; set; }

    /// <summary>
    /// Date of the assignment; null unless the status is Assigned.
    /// </summary>
    public DateOnly? AssignedDate { get; set; }

    /// <summary>
    /// Date of purchase.
    /// </summary>
    public DateOnly PurchaseDate { get; set; }

    /// <summary>
    /// Purchase price in CZK.
    /// </summary>
    public decimal PurchasePrice { get; set; }

    /// <summary>
    /// Last day of the warranty; null when there is no warranty.
    /// </summary>
    public DateOnly? WarrantyUntil { get; set; }

    /// <summary>
    /// Optional note.
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// True when the record is cancelled (soft deleted); such a record is read-only until restored.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Time of the cancellation; null for active records.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>
    /// Version of the record, sent back by the client with every change (optimistic concurrency).
    /// </summary>
    public int Version { get; set; }
}
