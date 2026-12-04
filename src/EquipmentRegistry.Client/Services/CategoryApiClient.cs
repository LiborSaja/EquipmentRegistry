using EquipmentRegistry.Client.Models;
using EquipmentRegistry.Common.Dto;

namespace EquipmentRegistry.Client.Services;

/// <summary>
/// Calls the category API.
/// </summary>
public class CategoryApiClient(HttpClient httpClient)
{
    /// <summary>
    /// Loads all categories sorted by name.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The categories, or the error.</returns>
    public async Task<ApiResult<IReadOnlyList<CategoryDto>>> GetAllAsync(CancellationToken ct = default)
    {
        var result = await ApiRequest.SendAsync<IReadOnlyList<CategoryDto>>(
            () => httpClient.GetAsync("api/categories", ct), ct);
        return result;
    }
}
