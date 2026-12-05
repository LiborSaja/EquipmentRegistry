using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.DataAccess.Interfaces;
using EquipmentRegistry.DataAccess.Options;
using EquipmentRegistry.DataAccess.Queries;
using EquipmentRegistry.DataAccess.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EquipmentRegistry.DataAccess.Repositories;

/// <summary>
/// Equipment repository over equipment.json. The records are held in memory; every change rewrites
/// the whole file. Registered as a singleton, so the data and the lock are shared by all requests.
/// </summary>
/// <remarks>
/// Every access to the list goes through one <see cref="SemaphoreSlim"/>, so checks and the write that
/// follows them can never interleave with another request. A write builds a new list and the in-memory
/// list is replaced only after the file was saved, so a failed write leaves the memory unchanged.
/// Because a published list is never modified and records are immutable, readers can keep using
/// the list they got after the lock is released.
/// </remarks>
public class JsonEquipmentRepository(
    JsonFileStore fileStore,
    ICategoryRepository categoryRepository,
    IOptions<StorageOptions> options,
    TimeProvider timeProvider,
    ILogger<JsonEquipmentRepository> logger) : IEquipmentRepository
{
    private const string FileName = "equipment.json";

    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly string _filePath = Path.Combine(options.Value.DataDirectory, FileName);

    // Null until LoadAsync runs; see GetLoadedItems for why it does not start as an empty list.
    private List<Equipment>? _items;

    /// <summary>
    /// Loads the records from the file into memory. Called once at application startup.
    /// A missing file means no records yet; it is created by the first write.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task LoadAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            fileStore.DeleteLeftoverTempFile(_filePath);

            if (File.Exists(_filePath))
            {
                var items = await fileStore.ReadAsync<List<Equipment>>(_filePath, ct);
                _items = items ?? [];
                logger.LogInformation("Loaded {Count} equipment records from {FilePath}.", _items.Count, _filePath);
            }
            else
            {
                _items = [];
                logger.LogInformation("File {FilePath} does not exist; starting with no equipment records.", _filePath);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<EquipmentSearchResult> SearchAsync(EquipmentQuery query, int skip, int take, CancellationToken ct)
    {
        var matching = await FindMatchingAsync(query, ct);

        var result = new EquipmentSearchResult
        {
            Items = [.. matching.Skip(skip).Take(take)],
            TotalCount = matching.Count
        };
        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EquipmentRow>> SearchAllAsync(EquipmentQuery query, CancellationToken ct)
    {
        var matching = await FindMatchingAsync(query, ct);
        return matching;
    }

    /// <inheritdoc />
    public async Task<string?> GetHighestInventoryNumberAsync(CancellationToken ct)
    {
        var items = await GetItemsAsync(ct);

        // The format has a fixed length, so the ordinal maximum is the highest number.
        var highest = items
            .Select(item => item.InventoryNumber)
            .Where(InventoryNumberHelper.IsValidFormat)
            .Max(StringComparer.Ordinal);
        return highest;
    }

    /// <inheritdoc />
    public async Task<Equipment?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var equipment = GetLoadedItems().Find(item => item.Id == id);
            return equipment;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<RepositoryWriteResult> AddAsync(Equipment equipment, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var items = GetLoadedItems();

            // Deleted records are included on purpose: an inventory number can never be reused.
            var isDuplicate = items.Exists(item => item.InventoryNumber == equipment.InventoryNumber);
            if (isDuplicate)
            {
                var duplicateResult = RepositoryWriteResult.Failure(RepositoryWriteStatus.DuplicateInventoryNumber);
                return duplicateResult;
            }

            var stored = equipment with
            {
                Id = Guid.NewGuid(),
                Version = 1,
                UpdatedAt = timeProvider.GetUtcNow()
            };
            var newItems = new List<Equipment>(items) { stored };

            await SaveAsync(newItems, ct);

            var result = RepositoryWriteResult.Success(stored);
            return result;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<RepositoryWriteResult> UpdateAsync(Equipment equipment, int expectedVersion, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var items = GetLoadedItems();

            var index = items.FindIndex(item => item.Id == equipment.Id);
            if (index < 0)
            {
                var notFoundResult = RepositoryWriteResult.Failure(RepositoryWriteStatus.NotFound);
                return notFoundResult;
            }

            if (items[index].Version != expectedVersion)
            {
                var conflictResult = RepositoryWriteResult.Failure(RepositoryWriteStatus.VersionConflict);
                return conflictResult;
            }

            // The record being updated is skipped, so it can keep its own inventory number.
            var isDuplicate = items.Exists(
                item => item.Id != equipment.Id && item.InventoryNumber == equipment.InventoryNumber);
            if (isDuplicate)
            {
                var duplicateResult = RepositoryWriteResult.Failure(RepositoryWriteStatus.DuplicateInventoryNumber);
                return duplicateResult;
            }

            var stored = equipment with
            {
                Version = expectedVersion + 1,
                UpdatedAt = timeProvider.GetUtcNow()
            };
            var newItems = new List<Equipment>(items);
            newItems[index] = stored;

            await SaveAsync(newItems, ct);

            var result = RepositoryWriteResult.Success(stored);
            return result;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<IReadOnlyList<EquipmentRow>> FindMatchingAsync(EquipmentQuery query, CancellationToken ct)
    {
        var items = await GetItemsAsync(ct);
        var categories = await categoryRepository.GetAllAsync(ct);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);

        var rows = items.Select(item => new EquipmentRow(item, categoryNames.GetValueOrDefault(item.CategoryId, string.Empty)));
        var matching = EquipmentQueryBuilder.Apply(rows, query);
        return matching;
    }

    private async Task<IReadOnlyList<Equipment>> GetItemsAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var items = GetLoadedItems().AsReadOnly();
            return items;
        }
        finally
        {
            _lock.Release();
        }
    }

    // Must be called under the lock. If the write throws, _items keeps the previous state,
    // which still matches the file on disk.
    private async Task SaveAsync(List<Equipment> newItems, CancellationToken ct)
    {
        await fileStore.WriteAsync(_filePath, newItems, ct);
        _items = newItems;
    }

    // Failing loudly is safer than starting with an empty list: the first write would then
    // overwrite the file with only the new record and all existing data would be lost.
    private List<Equipment> GetLoadedItems()
    {
        if (_items is null)
        {
            throw new InvalidOperationException("Equipment data have not been loaded; call LoadAsync at startup.");
        }

        return _items;
    }
}
