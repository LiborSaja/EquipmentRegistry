using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.DataAccess.Interfaces;

/// <summary>
/// Read-only access to the category list (the list is prefilled in categories.json, not edited in the app).
/// </summary>
public interface ICategoryRepository
{
    /// <summary>
    /// Returns all categories.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>All categories.</returns>
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct);

    /// <summary>
    /// Checks whether a category exists.
    /// </summary>
    /// <param name="id">Identifier of the category.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the category exists.</returns>
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
}
