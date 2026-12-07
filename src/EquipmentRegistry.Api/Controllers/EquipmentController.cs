using System.Net.Mime;
using EquipmentRegistry.Api.Extensions;
using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Common.Dto;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegistry.Api.Controllers;

/// <summary>
/// REST API of equipment records: list, detail, next inventory number, create, update, soft delete,
/// restore and CSV export.
/// </summary>
[ApiController]
[Route("api/equipment")]
public class EquipmentController(IEquipmentManager equipmentManager, IEquipmentExportManager exportManager)
    : ControllerBase
{
    /// <summary>
    /// Returns one page of the filtered and sorted equipment list.
    /// </summary>
    /// <param name="query">Filter, sorting and paging from the query string.</param>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>The page with <c>items</c>, <c>totalCount</c>, <c>page</c> and <c>pageSize</c>.</returns>
    [HttpGet]
    public async Task<IActionResult> GetList([FromQuery] EquipmentQuery query, CancellationToken ct)
    {
        var page = await equipmentManager.GetListAsync(query, ct);
        return Ok(page);
    }

    /// <summary>
    /// Suggests the inventory number for a new record (the highest existing number plus one).
    /// </summary>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns><c>{ "inventoryNumber": "INV-0041" }</c>; the number is null when INV-9999 is already used.</returns>
    [HttpGet("next-inventory-number")]
    public async Task<IActionResult> GetNextInventoryNumber(CancellationToken ct)
    {
        var nextNumber = await equipmentManager.GetNextInventoryNumberAsync(ct);
        return Ok(nextNumber);
    }

    /// <summary>
    /// Returns the detail of an equipment record, including a cancelled one.
    /// </summary>
    /// <param name="id">Identifier of the equipment record.</param>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>The record, or 404 as ProblemDetails.</returns>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await equipmentManager.GetByIdAsync(id, ct);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Creates a new equipment record.
    /// </summary>
    /// <param name="request">Values of the new record.</param>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>201 with the created record and its location, or 400 as ValidationProblemDetails.</returns>
    [HttpPost]
    public async Task<IActionResult> Create(SaveEquipmentRequest request, CancellationToken ct)
    {
        var result = await equipmentManager.CreateAsync(request, ct);
        return result.ToCreatedResult(this, nameof(GetById), equipment => new { id = equipment.Id });
    }

    /// <summary>
    /// Updates an existing equipment record.
    /// </summary>
    /// <param name="id">Identifier of the equipment record.</param>
    /// <param name="request">New values including the version loaded by the client.</param>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>The updated record, or 400 / 404 / 409 as ProblemDetails.</returns>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveEquipmentRequest request, CancellationToken ct)
    {
        var result = await equipmentManager.UpdateAsync(id, request, ct);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Cancels an equipment record (soft delete).
    /// </summary>
    /// <param name="id">Identifier of the equipment record.</param>
    /// <param name="version">The version loaded by the client; required.</param>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>The cancelled record, or 400 / 404 / 409 as ProblemDetails.</returns>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] int? version, CancellationToken ct)
    {
        var result = await equipmentManager.DeleteAsync(id, version, ct);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Restores a cancelled equipment record.
    /// </summary>
    /// <param name="id">Identifier of the equipment record.</param>
    /// <param name="version">The version loaded by the client; required.</param>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>The restored record, or 400 / 404 / 409 as ProblemDetails.</returns>
    [HttpPost("{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, [FromQuery] int? version, CancellationToken ct)
    {
        var result = await equipmentManager.RestoreAsync(id, version, ct);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Exports all records matching the filter, in the order of the list, to a CSV file.
    /// </summary>
    /// <param name="query">Filter and sorting from the query string; paging is ignored.</param>
    /// <param name="ct">Cancellation token; cancelled when the client disconnects.</param>
    /// <returns>The CSV file as a download.</returns>
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] EquipmentQuery query, CancellationToken ct)
    {
        var file = await exportManager.ExportCsvAsync(query, ct);
        return File(file.Content, MediaTypeNames.Text.Csv, file.FileName);
    }
}
