using EquipmentRegistry.Business.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegistry.Api.Controllers;

/// <summary>
/// REST API of the category list.
/// </summary>
[ApiController]
[Route("api/categories")]
public class CategoriesController(ICategoryManager categoryManager) : ControllerBase
{
    /// <summary>
    /// Returns all categories sorted by name in Czech order.
    /// </summary>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>All categories.</returns>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var categories = await categoryManager.GetAllAsync(ct);
        return Ok(categories);
    }
}
