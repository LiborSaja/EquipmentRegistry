using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.DataAccess.Interfaces;

/// <summary>
/// Access to equipment records. Writes enforce the uniqueness of the inventory number and the version
/// check under the same lock as the write itself, so two concurrent requests can never both succeed.
/// </summary>
/// <remarks>
/// Soft delete and restore are ordinary updates here (the Business layer sets IsDeleted / DeletedAt).
/// Business rules that depend on the current state (an assigned item cannot be deleted, a deleted item
/// is read-only) are checked by the Business layer on the record it read before calling
/// <see cref="UpdateAsync"/>. That is safe: if the record changed in between, its version changed too
/// and the update fails with <see cref="RepositoryWriteStatus.VersionConflict"/>.
/// </remarks>
public interface IEquipmentRepository
{
    /// <summary>
    /// Returns one page of the records matching the filter, in the requested order, with their category
    /// names. Filtering, sorting and paging are done by the storage, so a database can do them in its query.
    /// </summary>
    /// <param name="query">Filter and sorting; its paging properties are not used.</param>
    /// <param name="skip">Number of matching records to skip; already computed and checked by the caller.</param>
    /// <param name="take">Maximum number of records to return; already checked by the caller.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page of rows and the number of all matching records.</returns>
    Task<EquipmentSearchResult> SearchAsync(EquipmentQuery query, int skip, int take, CancellationToken ct);

    /// <summary>
    /// Returns all records matching the filter, in the requested order, with their category names (for the export).
    /// </summary>
    /// <param name="query">Filter and sorting; its paging properties are not used.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>All matching rows.</returns>
    Task<IReadOnlyList<EquipmentRow>> SearchAllAsync(EquipmentQuery query, CancellationToken ct);

    /// <summary>
    /// Returns the highest inventory number in the format INV-0000 among all records including the deleted ones.
    /// Records with an inventory number in another format are skipped.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The highest inventory number, or null when no record has a valid one.</returns>
    Task<string?> GetHighestInventoryNumberAsync(CancellationToken ct);

    /// <summary>
    /// Returns a record by its identifier, including a deleted one.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The record, or null when it does not exist.</returns>
    Task<Equipment?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Adds a new record. The repository assigns a new Id, Version 1 and UpdatedAt.
    /// </summary>
    /// <param name="equipment">The record to add; its Id, Version and UpdatedAt are ignored.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The stored record, or <see cref="RepositoryWriteStatus.DuplicateInventoryNumber"/>
    /// when any record (including a deleted one) already has the inventory number.</returns>
    Task<RepositoryWriteResult> AddAsync(Equipment equipment, CancellationToken ct);

    /// <summary>
    /// Replaces an existing record when its stored version equals <paramref name="expectedVersion"/>.
    /// On success the version is incremented and UpdatedAt is set.
    /// </summary>
    /// <param name="equipment">The new state of the record, identified by its Id; its Version and UpdatedAt are ignored.</param>
    /// <param name="expectedVersion">The version the caller loaded.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The stored record, or <see cref="RepositoryWriteStatus.NotFound"/>,
    /// <see cref="RepositoryWriteStatus.VersionConflict"/> or
    /// <see cref="RepositoryWriteStatus.DuplicateInventoryNumber"/> (another record has the number).</returns>
    Task<RepositoryWriteResult> UpdateAsync(Equipment equipment, int expectedVersion, CancellationToken ct);
}
