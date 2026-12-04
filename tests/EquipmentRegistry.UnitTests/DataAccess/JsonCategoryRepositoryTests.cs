namespace EquipmentRegistry.UnitTests.DataAccess;

public class JsonCategoryRepositoryTests
{
    [Fact]
    public async Task LoadAsync_BaseDataSet_LoadsAllCategories()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = directory.CreateCategoryRepository();
        await repository.LoadAsync(CancellationToken.None);

        var categories = await repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(8, categories.Count);
        Assert.Contains(categories, category => category.Name == "Čtečka");
    }

    [Fact]
    public async Task LoadAsync_MissingFile_StartsWithNoCategories()
    {
        using var directory = TestDataDirectory.CreateEmpty();
        var repository = directory.CreateCategoryRepository();
        await repository.LoadAsync(CancellationToken.None);

        var categories = await repository.GetAllAsync(CancellationToken.None);

        Assert.Empty(categories);
    }

    [Fact]
    public async Task ExistsAsync_ExistingId_ReturnsTrue()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = directory.CreateCategoryRepository();
        await repository.LoadAsync(CancellationToken.None);

        var exists = await repository.ExistsAsync(Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000008"), CancellationToken.None);

        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsAsync_UnknownId_ReturnsFalse()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = directory.CreateCategoryRepository();
        await repository.LoadAsync(CancellationToken.None);

        var exists = await repository.ExistsAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(exists);
    }

    [Fact]
    public async Task GetAllAsync_NotLoaded_ThrowsInvalidOperationException()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = directory.CreateCategoryRepository();

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.GetAllAsync(CancellationToken.None));
    }
}
