using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Results;

namespace EquipmentRegistry.Business.Interfaces;

/// <summary>
/// Business operations with equipment records: list, detail, suggestion of the next inventory number,
/// create, update, soft delete and restore.
/// </summary>
public interface IEquipmentManager
{
    /// <summary>
    /// Returns one page of the filtered and sorted list. A page number below 1 means the first page,
    /// an invalid page size is replaced by the default or the maximum. A page beyond the last one
    /// returns no items, but the real total count.
    /// </summary>
    /// <param name="query">Filter, sorting and paging.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page of records with the total count of matching records. A list query cannot fail,
    /// so the page is returned directly, not as an <see cref="OperationResult{T}"/>.</returns>
    Task<PagedResult<EquipmentListItemDto>> GetListAsync(EquipmentQuery query, CancellationToken ct);

    /// <summary>
    /// Returns the detail of a record, including a cancelled one.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The record, or a NotFound error.</returns>
    Task<OperationResult<EquipmentDetailDto>> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Suggests the inventory number for a new record: the highest existing number among all records,
    /// including the cancelled ones, plus one. Records with an invalid inventory number are skipped.
    /// The suggestion is only a hint; uniqueness is still checked when the record is created.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The suggested number (INV-0001 when there are no records), or a null number when
    /// INV-9999 is already used. It cannot fail, so it is returned directly.</returns>
    Task<NextInventoryNumberDto> GetNextInventoryNumberAsync(CancellationToken ct);

    /// <summary>
    /// Creates a new record.
    /// </summary>
    /// <param name="request">Values of the new record; its version is ignored.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created record with version 1, or a Validation error with errors per field
    /// (including an inventory number already used by any record, even a cancelled one).</returns>
    Task<OperationResult<EquipmentDetailDto>> CreateAsync(SaveEquipmentRequest request, CancellationToken ct);

    /// <summary>
    /// Updates an active record.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="request">New values including the version loaded by the client.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated record; a Validation error (missing version, invalid values, duplicate
    /// inventory number), NotFound, or Conflict (stale version, cancelled record).</returns>
    Task<OperationResult<EquipmentDetailDto>> UpdateAsync(Guid id, SaveEquipmentRequest request, CancellationToken ct);

    /// <summary>
    /// Cancels a record (soft delete): sets the cancellation flag and time, the record stays stored.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="version">The version loaded by the client; required.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The cancelled record with its new version; a Validation error (missing version),
    /// NotFound, or Conflict (stale version, already cancelled, assigned equipment).</returns>
    Task<OperationResult<EquipmentDetailDto>> DeleteAsync(Guid id, int? version, CancellationToken ct);

    /// <summary>
    /// Restores a cancelled record, so it can be edited again.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="version">The version loaded by the client; required.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The restored record with its new version; a Validation error (missing version),
    /// NotFound, or Conflict (stale version, record not cancelled).</returns>
    Task<OperationResult<EquipmentDetailDto>> RestoreAsync(Guid id, int? version, CancellationToken ct);
}
