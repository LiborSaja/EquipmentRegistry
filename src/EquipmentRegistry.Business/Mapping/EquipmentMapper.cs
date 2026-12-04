using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.Business.Mapping;

/// <summary>
/// Converts between entities and DTOs. Values from a request are normalized the same way the field
/// rules check them (trimmed, empty text stored as null).
/// </summary>
public static class EquipmentMapper
{
    /// <summary>
    /// Creates the detail DTO of a record.
    /// </summary>
    /// <param name="equipment">The record.</param>
    /// <returns>The detail DTO.</returns>
    public static EquipmentDetailDto ToDetailDto(Equipment equipment)
    {
        var dto = new EquipmentDetailDto
        {
            Id = equipment.Id,
            InventoryNumber = equipment.InventoryNumber,
            Name = equipment.Name,
            CategoryId = equipment.CategoryId,
            Status = equipment.Status,
            AssignedTo = equipment.AssignedTo,
            AssignedDate = equipment.AssignedDate,
            PurchaseDate = equipment.PurchaseDate,
            PurchasePrice = equipment.PurchasePrice,
            WarrantyUntil = equipment.WarrantyUntil,
            Note = equipment.Note,
            IsDeleted = equipment.IsDeleted,
            DeletedAt = equipment.DeletedAt,
            Version = equipment.Version
        };
        return dto;
    }

    /// <summary>
    /// Creates a row of the equipment table.
    /// </summary>
    /// <param name="equipment">The record.</param>
    /// <param name="categoryName">Displayed name of the record's category.</param>
    /// <returns>The table row.</returns>
    public static EquipmentListItemDto ToListItemDto(Equipment equipment, string categoryName)
    {
        var dto = new EquipmentListItemDto
        {
            Id = equipment.Id,
            InventoryNumber = equipment.InventoryNumber,
            Name = equipment.Name,
            CategoryId = equipment.CategoryId,
            CategoryName = categoryName,
            Status = equipment.Status,
            AssignedTo = equipment.AssignedTo,
            IsDeleted = equipment.IsDeleted,
            Version = equipment.Version
        };
        return dto;
    }

    /// <summary>
    /// Creates the DTO of a category.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <returns>The category DTO.</returns>
    public static CategoryDto ToCategoryDto(Category category)
    {
        var dto = new CategoryDto
        {
            Id = category.Id,
            Name = category.Name
        };
        return dto;
    }

    /// <summary>
    /// Creates a new active record from a request. The repository assigns its Id and version.
    /// </summary>
    /// <param name="request">A request that already passed validation.</param>
    /// <returns>The new record.</returns>
    public static Equipment ToNewEntity(SaveEquipmentRequest request)
    {
        var equipment = ApplyRequest(new Equipment(), request);
        return equipment;
    }

    /// <summary>
    /// Returns a copy of the record with the values from the request. Id, the cancellation state and
    /// the version are kept – they are never changed by the edited values.
    /// </summary>
    /// <param name="equipment">The current record.</param>
    /// <param name="request">A request that already passed validation.</param>
    /// <returns>The changed copy of the record.</returns>
    public static Equipment ApplyRequest(Equipment equipment, SaveEquipmentRequest request)
    {
        // The required values are not null here, because the request passed validation.
        var changed = equipment with
        {
            InventoryNumber = InventoryNumberHelper.Normalize(request.InventoryNumber),
            Name = TextNormalizer.TrimToNull(request.Name) ?? string.Empty,
            CategoryId = request.CategoryId!.Value,
            Status = request.Status!.Value,
            AssignedTo = TextNormalizer.TrimToNull(request.AssignedTo),
            AssignedDate = request.AssignedDate,
            PurchaseDate = request.PurchaseDate!.Value,
            PurchasePrice = request.PurchasePrice!.Value,
            WarrantyUntil = request.WarrantyUntil,
            Note = TextNormalizer.TrimToNull(request.Note)
        };
        return changed;
    }
}
