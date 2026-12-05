using EquipmentRegistry.Business.Validation;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.Business.Mapping;

/// <summary>
/// Converts between entities, DTOs and validated values.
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
    /// <param name="row">The record with its category name.</param>
    /// <returns>The table row.</returns>
    public static EquipmentListItemDto ToListItemDto(EquipmentRow row)
    {
        var equipment = row.Equipment;
        var dto = new EquipmentListItemDto
        {
            Id = equipment.Id,
            InventoryNumber = equipment.InventoryNumber,
            Name = equipment.Name,
            CategoryId = equipment.CategoryId,
            CategoryName = row.CategoryName,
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
    /// Creates a new active record from validated values. The repository assigns its Id and version.
    /// </summary>
    /// <param name="values">Values that passed validation.</param>
    /// <returns>The new record.</returns>
    public static Equipment ToNewEntity(ValidEquipmentValues values)
    {
        var equipment = ApplyValues(new Equipment(), values);
        return equipment;
    }

    /// <summary>
    /// Returns a copy of the record with the validated values. Id, the cancellation state and
    /// the version are kept – they are never changed by the edited values.
    /// </summary>
    /// <param name="equipment">The current record.</param>
    /// <param name="values">Values that passed validation.</param>
    /// <returns>The changed copy of the record.</returns>
    public static Equipment ApplyValues(Equipment equipment, ValidEquipmentValues values)
    {
        var changed = equipment with
        {
            InventoryNumber = values.InventoryNumber,
            Name = values.Name,
            CategoryId = values.CategoryId,
            Status = values.Status,
            AssignedTo = values.AssignedTo,
            AssignedDate = values.AssignedDate,
            PurchaseDate = values.PurchaseDate,
            PurchasePrice = values.PurchasePrice,
            WarrantyUntil = values.WarrantyUntil,
            Note = values.Note
        };
        return changed;
    }
}
