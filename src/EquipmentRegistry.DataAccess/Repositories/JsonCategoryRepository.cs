using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.DataAccess.Interfaces;
using EquipmentRegistry.DataAccess.Options;
using EquipmentRegistry.DataAccess.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EquipmentRegistry.DataAccess.Repositories;

/// <summary>
/// Category repository over categories.json. The list is loaded once at startup and never changes
/// afterwards, so unlike the equipment repository it needs no lock.
/// </summary>
public class JsonCategoryRepository(
    JsonFileStore fileStore,
    IOptions<StorageOptions> options,
    ILogger<JsonCategoryRepository> logger) : ICategoryRepository
{
    private const string FileName = "categories.json";

    private readonly string _filePath = Path.Combine(options.Value.DataDirectory, FileName);

    private List<Category>? _categories;

    /// <summary>
    /// Loads the categories from the file into memory. Called once at application startup.
    /// A missing file is logged as a warning and the application runs with no categories.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task LoadAsync(CancellationToken ct)
    {
        if (File.Exists(_filePath))
        {
            var categories = await fileStore.ReadAsync<List<Category>>(_filePath, ct);
            _categories = categories ?? [];
            logger.LogInformation("Loaded {Count} categories from {FilePath}.", _categories.Count, _filePath);
        }
        else
        {
            _categories = [];
            logger.LogWarning("File {FilePath} does not exist; no categories are available.", _filePath);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<Category> categories = GetLoadedCategories().AsReadOnly();
        var result = Task.FromResult(categories);
        return result;
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(Guid id, CancellationToken ct)
    {
        var exists = GetLoadedCategories().Exists(category => category.Id == id);
        var result = Task.FromResult(exists);
        return result;
    }

    private List<Category> GetLoadedCategories()
    {
        if (_categories is null)
        {
            throw new InvalidOperationException("Categories have not been loaded; call LoadAsync at startup.");
        }

        return _categories;
    }
}
