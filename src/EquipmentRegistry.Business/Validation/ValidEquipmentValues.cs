using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.Business.Validation;

/// <summary>
/// Values of an equipment request that passed validation, already normalized. Only
/// <see cref="EquipmentValidator"/> creates them, so the required values are never missing here.
/// </summary>
public sealed record ValidEquipmentValues
{
    public required string InventoryNumber { get; init; }

    public required string Name { get; init; }

    public required Guid CategoryId { get; init; }

    public required EquipmentStatus Status { get; init; }

    public string? AssignedTo { get; init; }

    public DateOnly? AssignedDate { get; init; }

    public required DateOnly PurchaseDate { get; init; }

    public required decimal PurchasePrice { get; init; }

    public DateOnly? WarrantyUntil { get; init; }

    public string? Note { get; init; }
}
