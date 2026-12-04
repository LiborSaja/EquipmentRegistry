namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// Category from the category list.
/// </summary>
public class CategoryDto
{
    /// <summary>
    /// Identifier of the category.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Displayed name of the category.
    /// </summary>
    public string Name { get; set; } = string.Empty;
}
