using EquipmentRegistry.Common.Dto;

namespace EquipmentRegistry.Business.Interfaces;

/// <summary>
/// Access to the category list.
/// </summary>
public interface ICategoryManager
{
    /// <summary>
    /// Returns all categories sorted by name in Czech order.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>All categories.</returns>
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct);
}
