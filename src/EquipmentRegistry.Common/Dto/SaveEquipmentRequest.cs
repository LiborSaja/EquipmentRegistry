using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// Values for creating or updating an equipment record. Required values are nullable on purpose:
/// a missing value is reported by the field rules as a field error, not as a JSON binding error.
/// A record, so two requests with the same values are equal (used by the popup to detect unsaved changes).
/// </summary>
public sealed record SaveEquipmentRequest
{
    /// <summary>
    /// Inventory number in the format INV-0000, unique among all records including cancelled ones. Required.
    /// </summary>
    public string? InventoryNumber { get; set; }

    /// <summary>
    /// Name of the equipment. Required, at most 100 characters.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Identifier of an existing category. Required.
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// Status of the equipment. Required.
    /// </summary>
    public EquipmentStatus? Status { get; set; }

    /// <summary>
    /// Name of the employee. Required for the Assigned status (at most 100 characters), must be empty otherwise.
    /// </summary>
    public string? AssignedTo { get; set; }

    /// <summary>
    /// Date of the assignment. Required for the Assigned status, must be empty otherwise;
    /// not in the future and not before the purchase date.
    /// </summary>
    public DateOnly? AssignedDate { get; set; }

    /// <summary>
    /// Date of purchase. Required, not in the future.
    /// </summary>
    public DateOnly? PurchaseDate { get; set; }

    /// <summary>
    /// Purchase price in CZK. Required, not negative, at most two decimal places.
    /// </summary>
    public decimal? PurchasePrice { get; set; }

    /// <summary>
    /// Last day of the warranty. Optional, not before the purchase date.
    /// </summary>
    public DateOnly? WarrantyUntil { get; set; }

    /// <summary>
    /// Optional note, at most 1000 characters.
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Version of the record loaded by the client. Required for an update, ignored when creating.
    /// </summary>
    public int? Version { get; set; }

    /// <summary>
    /// Returns a copy with the values as they are checked and stored: texts trimmed, empty optional texts
    /// as null and a missing inventory number as an empty string.
    /// </summary>
    /// <returns>The normalized copy.</returns>
    public SaveEquipmentRequest Normalized()
    {
        var normalized = this with
        {
            InventoryNumber = InventoryNumberHelper.Normalize(InventoryNumber),
            Name = TextNormalizer.TrimToNull(Name),
            AssignedTo = TextNormalizer.TrimToNull(AssignedTo),
            Note = TextNormalizer.TrimToNull(Note)
        };
        return normalized;
    }
}
