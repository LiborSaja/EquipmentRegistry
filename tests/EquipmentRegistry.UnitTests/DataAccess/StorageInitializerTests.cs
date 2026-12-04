using EquipmentRegistry.DataAccess.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace EquipmentRegistry.UnitTests.DataAccess;

public class StorageInitializerTests
{
    [Fact]
    public async Task StartAsync_BaseDataSet_LoadsBothRepositories()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var equipmentRepository = directory.CreateEquipmentRepository();
        var categoryRepository = directory.CreateCategoryRepository();
        var initializer = new StorageInitializer(
            directory.CreateOptions(), equipmentRepository, categoryRepository, NullLogger<StorageInitializer>.Instance);

        await initializer.StartAsync(CancellationToken.None);

        Assert.Equal(40, (await equipmentRepository.GetAllAsync(CancellationToken.None)).Count);
        Assert.Equal(8, (await categoryRepository.GetAllAsync(CancellationToken.None)).Count);
    }

    [Fact]
    public async Task StartAsync_MissingDirectory_CreatesItAndStartsEmpty()
    {
        using var directory = TestDataDirectory.CreateEmpty();
        Directory.Delete(directory.DirectoryPath);
        var equipmentRepository = directory.CreateEquipmentRepository();
        var categoryRepository = directory.CreateCategoryRepository();
        var initializer = new StorageInitializer(
            directory.CreateOptions(), equipmentRepository, categoryRepository, NullLogger<StorageInitializer>.Instance);

        await initializer.StartAsync(CancellationToken.None);

        Assert.True(Directory.Exists(directory.DirectoryPath));
        Assert.Empty(await equipmentRepository.GetAllAsync(CancellationToken.None));
        Assert.Empty(await categoryRepository.GetAllAsync(CancellationToken.None));
    }
}
