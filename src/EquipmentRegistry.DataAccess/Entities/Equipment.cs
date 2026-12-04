using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.DataAccess.Entities;

/// <summary>
/// Equipment record as stored in equipment.json. Immutable: a change creates a new instance with
/// a <c>with</c> expression, so records held in the repository's memory cannot be modified from outside.
/// </summary>
public sealed record Equipment
{
    public Guid Id { get; init; }

    public string InventoryNumber { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public Guid CategoryId { get; init; }

    public EquipmentStatus Status { get; init; }

    public string? AssignedTo { get; init; }

    public DateOnly? AssignedDate { get; init; }

    public DateOnly PurchaseDate { get; init; }

    public decimal PurchasePrice { get; init; }

    public DateOnly? WarrantyUntil { get; init; }

    public string? Note { get; init; }

    public bool IsDeleted { get; init; }

    public DateTimeOffset? DeletedAt { get; init; }

    public int Version { get; init; }

    /// <summary>
    /// Time of the last change. Not part of the assignment's data model, but present in the supplied
    /// data, so it is kept and updated to avoid losing it when the file is rewritten.
    /// </summary>
    public DateTimeOffset? UpdatedAt { get; init; }
}
