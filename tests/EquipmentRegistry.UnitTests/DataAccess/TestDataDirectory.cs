using EquipmentRegistry.DataAccess.Options;
using EquipmentRegistry.DataAccess.Repositories;
using EquipmentRegistry.DataAccess.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace EquipmentRegistry.UnitTests.DataAccess;

// Temporary data directory for one test, optionally filled with a copy of the base data set
// (copied to the test output from tests/TestData/zakladni-sada). Deleted on dispose.
internal sealed class TestDataDirectory : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    public static readonly string BaseDataPath = Path.Combine(AppContext.BaseDirectory, "BaseData");

    private TestDataDirectory(string directoryPath)
    {
        DirectoryPath = directoryPath;
    }

    public string DirectoryPath { get; }

    public string EquipmentFilePath
    {
        get
        {
            var filePath = Path.Combine(DirectoryPath, "equipment.json");
            return filePath;
        }
    }

    public string CategoriesFilePath
    {
        get
        {
            var filePath = Path.Combine(DirectoryPath, "categories.json");
            return filePath;
        }
    }

    public static TestDataDirectory CreateEmpty()
    {
        var directoryPath = Path.Combine(Path.GetTempPath(), "EquipmentRegistryTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directoryPath);

        var directory = new TestDataDirectory(directoryPath);
        return directory;
    }

    public static TestDataDirectory CreateWithBaseData()
    {
        var directory = CreateEmpty();

        foreach (var file in Directory.GetFiles(BaseDataPath, "*.json"))
        {
            File.Copy(file, Path.Combine(directory.DirectoryPath, Path.GetFileName(file)));
        }

        return directory;
    }

    public IOptions<StorageOptions> CreateOptions()
    {
        var options = Options.Create(new StorageOptions { DataDirectory = DirectoryPath });
        return options;
    }

    public JsonEquipmentRepository CreateEquipmentRepository(JsonCategoryRepository categoryRepository)
    {
        var repository = new JsonEquipmentRepository(
            new JsonFileStore(NullLogger<JsonFileStore>.Instance),
            categoryRepository,
            CreateOptions(),
            new FakeTimeProvider(Now),
            NullLogger<JsonEquipmentRepository>.Instance);
        return repository;
    }

    // The equipment repository reads category names from the category repository, so both are loaded.
    public async Task<JsonEquipmentRepository> CreateLoadedEquipmentRepositoryAsync()
    {
        var categoryRepository = CreateCategoryRepository();
        await categoryRepository.LoadAsync(CancellationToken.None);

        var repository = CreateEquipmentRepository(categoryRepository);
        await repository.LoadAsync(CancellationToken.None);
        return repository;
    }

    public JsonCategoryRepository CreateCategoryRepository()
    {
        var repository = new JsonCategoryRepository(
            new JsonFileStore(NullLogger<JsonFileStore>.Instance),
            CreateOptions(),
            NullLogger<JsonCategoryRepository>.Instance);
        return repository;
    }

    public void Dispose()
    {
        if (Directory.Exists(DirectoryPath))
        {
            Directory.Delete(DirectoryPath, recursive: true);
        }
    }
}
