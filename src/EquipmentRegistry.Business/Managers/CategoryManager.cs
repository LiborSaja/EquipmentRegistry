using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Business.Mapping;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.Business.Managers;

/// <summary>
/// Provides the category list for the filter and the form.
/// </summary>
public class CategoryManager(ICategoryRepository categoryRepository) : ICategoryManager
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct)
    {
        var categories = await categoryRepository.GetAllAsync(ct);

        var result = categories
            .OrderBy(category => category.Name, CzechComparer.Instance)
            .Select(EquipmentMapper.ToCategoryDto)
            .ToList();
        return result;
    }
}
