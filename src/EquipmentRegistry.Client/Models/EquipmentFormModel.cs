using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.Client.Models;

/// <summary>
/// Values edited in the equipment popup. Remembers the values it was created with, so the popup can
/// find out whether the user has unsaved changes.
/// </summary>
public class EquipmentFormModel
{
    private SaveEquipmentRequest _originalValues = new();

    private EquipmentFormModel()
    {
    }

    /// <summary>
    /// Inventory number in the format INV-0000.
    /// </summary>
    public string? InventoryNumber { get; set; }

    /// <summary>
    /// Name of the equipment.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Identifier of the selected category; null until the user selects one.
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// Status of the equipment.
    /// </summary>
    public EquipmentStatus Status { get; set; }

    /// <summary>
    /// Name of the employee; used only for the Assigned status.
    /// </summary>
    public string? AssignedTo { get; set; }

    /// <summary>
    /// Date of the assignment; used only for the Assigned status.
    /// </summary>
    public DateOnly? AssignedDate { get; set; }

    /// <summary>
    /// Date of purchase.
    /// </summary>
    public DateOnly? PurchaseDate { get; set; }

    /// <summary>
    /// Purchase price in CZK.
    /// </summary>
    public decimal? PurchasePrice { get; set; }

    /// <summary>
    /// Last day of the warranty.
    /// </summary>
    public DateOnly? WarrantyUntil { get; set; }

    /// <summary>
    /// Optional note.
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Version of the loaded record; null for a new record.
    /// </summary>
    public int? Version { get; private set; }

    /// <summary>
    /// Creates an empty form for a new record; the status is preset to In stock. The suggested inventory
    /// number is part of the starting values, so it does not count as an unsaved change.
    /// </summary>
    /// <param name="inventoryNumber">Suggested inventory number; null to leave the field empty.</param>
    /// <returns>The form model.</returns>
    public static EquipmentFormModel CreateEmpty(string? inventoryNumber)
    {
        var model = new EquipmentFormModel
        {
            InventoryNumber = inventoryNumber,
            Status = EquipmentStatus.InStock
        };
        model.RememberOriginalValues();
        return model;
    }

    /// <summary>
    /// Creates a form filled with the values of a loaded record, including its version.
    /// </summary>
    /// <param name="record">The loaded record.</param>
    /// <returns>The form model.</returns>
    public static EquipmentFormModel FromDetail(EquipmentDetailDto record)
    {
        var model = new EquipmentFormModel
        {
            InventoryNumber = record.InventoryNumber,
            Name = record.Name,
            CategoryId = record.CategoryId,
            Status = record.Status,
            AssignedTo = record.AssignedTo,
            AssignedDate = record.AssignedDate,
            PurchaseDate = record.PurchaseDate,
            PurchasePrice = record.PurchasePrice,
            WarrantyUntil = record.WarrantyUntil,
            Note = record.Note,
            Version = record.Version
        };
        model.RememberOriginalValues();
        return model;
    }

    /// <summary>
    /// Converts the form to the request sent to the API.
    /// </summary>
    /// <returns>The request with the current values and the version of the loaded record.</returns>
    public SaveEquipmentRequest ToRequest()
    {
        // The assignment fields are shown only for the Assigned status. Values typed before the user
        // switched to another status stay in the form (switching back restores them), but are not sent,
        // because other statuses must not have them.
        var isAssigned = Status == EquipmentStatus.Assigned;

        var request = new SaveEquipmentRequest
        {
            InventoryNumber = InventoryNumber,
            Name = Name,
            CategoryId = CategoryId,
            Status = Status,
            AssignedTo = isAssigned ? AssignedTo : null,
            AssignedDate = isAssigned ? AssignedDate : null,
            PurchaseDate = PurchaseDate,
            PurchasePrice = PurchasePrice,
            WarrantyUntil = WarrantyUntil,
            Note = Note,
            Version = Version
        };
        return request;
    }

    /// <summary>
    /// Checks whether saving the form would change the values it was created with.
    /// </summary>
    /// <returns>True when the user has unsaved changes.</returns>
    public bool IsDirty()
    {
        var currentValues = ToRequest();
        var isDirty = !HaveSameValues(currentValues, _originalValues);
        return isDirty;
    }

    private void RememberOriginalValues()
    {
        _originalValues = ToRequest();
    }

    // Texts are compared the way the server stores them (trimmed, empty as null), so e.g. a note
    // typed and deleted again is not reported as a change.
    private static bool HaveSameValues(SaveEquipmentRequest current, SaveEquipmentRequest original)
    {
        var haveSameValues =
            TextNormalizer.TrimToNull(current.InventoryNumber) == TextNormalizer.TrimToNull(original.InventoryNumber)
            && TextNormalizer.TrimToNull(current.Name) == TextNormalizer.TrimToNull(original.Name)
            && current.CategoryId == original.CategoryId
            && current.Status == original.Status
            && TextNormalizer.TrimToNull(current.AssignedTo) == TextNormalizer.TrimToNull(original.AssignedTo)
            && current.AssignedDate == original.AssignedDate
            && current.PurchaseDate == original.PurchaseDate
            && current.PurchasePrice == original.PurchasePrice
            && current.WarrantyUntil == original.WarrantyUntil
            && TextNormalizer.TrimToNull(current.Note) == TextNormalizer.TrimToNull(original.Note);
        return haveSameValues;
    }
}
