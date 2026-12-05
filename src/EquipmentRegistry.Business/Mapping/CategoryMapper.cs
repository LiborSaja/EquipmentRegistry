using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.Business.Mapping;

/// <summary>
/// Converts categories to DTOs.
/// </summary>
public static class CategoryMapper
{
    /// <summary>
    /// Creates the DTO of a category.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <returns>The category DTO.</returns>
    public static CategoryDto ToDto(Category category)
    {
        var dto = new CategoryDto
        {
            Id = category.Id,
            Name = category.Name
        };
        return dto;
    }
}
