using System.Text.Json;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.UnitTests.DataAccess;

public class JsonEquipmentRepositoryTests
{
    private static readonly Guid Inv0001Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000001");
    private static readonly Guid Inv0002Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000002");
    private static readonly Guid Inv0033Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000033");
    private static readonly Guid Inv0034Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000034");
    private static readonly Guid NotebookCategoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000001");
    private static readonly DateTimeOffset BaseDataUpdatedAt = new(2026, 12, 3, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ChangedAt = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task LoadAsync_BaseDataSet_LoadsAllRecordsWithFields()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var items = await repository.GetAllRecordsAsync();

        Assert.Equal(40, items.Count);
        Assert.Equal(3, items.Count(item => item.IsDeleted));
        Assert.All(items, item => Assert.Equal(BaseDataUpdatedAt, item.UpdatedAt));

        var assigned = items.Single(item => item.InventoryNumber == "INV-0001");
        Assert.Equal(Inv0001Id, assigned.Id);
        Assert.Equal("Lenovo ThinkPad T14 Gen 5", assigned.Name);
        Assert.Equal(NotebookCategoryId, assigned.CategoryId);
        Assert.Equal(EquipmentStatus.Assigned, assigned.Status);
        Assert.Equal("Jana Nováková", assigned.AssignedTo);
        Assert.Equal(new DateOnly(2025, 10, 19), assigned.AssignedDate);
        Assert.Equal(new DateOnly(2025, 10, 9), assigned.PurchaseDate);
        Assert.Equal(new DateOnly(2028, 10, 9), assigned.WarrantyUntil);
        Assert.Equal("Včetně originální nabíječky a brašny.", assigned.Note);

        Assert.Equal(4567.89m, items.Single(item => item.InventoryNumber == "INV-0033").PurchasePrice);
        Assert.Equal(7, items.Single(item => item.InventoryNumber == "INV-0034").Version);

        var deleted = items.Single(item => item.InventoryNumber == "INV-0900");
        Assert.True(deleted.IsDeleted);
        Assert.Equal(new DateTimeOffset(2026, 2, 6, 8, 0, 0, TimeSpan.Zero), deleted.DeletedAt);
        Assert.Equal(EquipmentStatus.Retired, deleted.Status);
    }

    [Fact]
    public async Task LoadAsync_MissingFile_StartsEmptyAndCreatesFileOnFirstWrite()
    {
        using var directory = TestDataDirectory.CreateEmpty();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var itemsBefore = await repository.GetAllRecordsAsync();
        var result = await repository.AddAsync(CreateEquipment("INV-0500"), CancellationToken.None);

        Assert.Empty(itemsBefore);
        Assert.True(result.IsSuccess);
        Assert.True(File.Exists(directory.EquipmentFilePath));
    }

    [Fact]
    public async Task LoadAsync_LeftoverTempFile_DeletesItAndLoadsOriginalFile()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var tempPath = directory.EquipmentFilePath + ".tmp";
        await File.WriteAllTextAsync(tempPath, "[ { \"half-written");

        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var items = await repository.GetAllRecordsAsync();
        Assert.False(File.Exists(tempPath));
        Assert.Equal(40, items.Count);
    }

    [Fact]
    public async Task SearchAllAsync_NotLoaded_ThrowsInvalidOperationException()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = directory.CreateEquipmentRepository(directory.CreateCategoryRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.SearchAllAsync(new EquipmentQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_SecondPage_ReturnsThatPageWithCategoryNamesAndTotalCount()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var result = await repository.SearchAsync(new EquipmentQuery(), skip: 10, take: 10, CancellationToken.None);

        Assert.Equal(37, result.TotalCount);
        Assert.Equal(10, result.Items.Count);
        Assert.Equal("INV-0011", result.Items[0].Equipment.InventoryNumber);
        Assert.All(result.Items, row => Assert.False(string.IsNullOrEmpty(row.CategoryName)));
    }

    [Fact]
    public async Task SearchAsync_SkipBeyondLastRecord_ReturnsNoItemsWithRealTotalCount()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var result = await repository.SearchAsync(new EquipmentQuery(), skip: int.MaxValue, take: 10, CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(37, result.TotalCount);
    }

    [Fact]
    public async Task SearchAllAsync_UnknownCategory_ReturnsEmptyCategoryName()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var added = await repository.AddAsync(CreateEquipment("INV-0500") with { CategoryId = Guid.NewGuid() }, CancellationToken.None);

        var rows = await repository.SearchAllAsync(new EquipmentQuery { Search = "INV-0500" }, CancellationToken.None);

        var row = Assert.Single(rows);
        Assert.Equal(added.Equipment!.Id, row.Equipment.Id);
        Assert.Equal(string.Empty, row.CategoryName);
    }

    [Fact]
    public async Task GetHighestInventoryNumberAsync_BaseDataSet_IncludesDeletedRecords()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var highest = await repository.GetHighestInventoryNumberAsync(CancellationToken.None);

        Assert.Equal("INV-0900", highest);
    }

    [Fact]
    public async Task GetHighestInventoryNumberAsync_NoRecords_ReturnsNull()
    {
        using var directory = TestDataDirectory.CreateEmpty();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var highest = await repository.GetHighestInventoryNumberAsync(CancellationToken.None);

        Assert.Null(highest);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsRecord()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var equipment = await repository.GetByIdAsync(Inv0034Id, CancellationToken.None);

        Assert.NotNull(equipment);
        Assert.Equal("INV-0034", equipment.InventoryNumber);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var equipment = await repository.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(equipment);
    }

    [Fact]
    public async Task AddAsync_NewInventoryNumber_StoresRecordWithNewIdAndVersionOne()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var equipment = CreateEquipment("INV-0500") with { Id = Guid.Empty, Version = 99, UpdatedAt = ChangedAt };

        var result = await repository.AddAsync(equipment, CancellationToken.None);

        Assert.Equal(RepositoryWriteStatus.Success, result.Status);
        Assert.NotNull(result.Equipment);
        Assert.NotEqual(Guid.Empty, result.Equipment.Id);
        Assert.Equal(1, result.Equipment.Version);
        Assert.Equal(ChangedAt, result.Equipment.UpdatedAt);
        Assert.Equal(41, (await repository.GetAllRecordsAsync()).Count);

        var reloaded = await directory.CreateLoadedEquipmentRepositoryAsync();
        Assert.Equal(result.Equipment, await reloaded.GetByIdAsync(result.Equipment.Id, CancellationToken.None));
    }

    [Theory]
    [InlineData("INV-0001")]
    [InlineData("INV-0900")]
    public async Task AddAsync_ExistingInventoryNumber_ReturnsDuplicate(string inventoryNumber)
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var result = await repository.AddAsync(CreateEquipment(inventoryNumber), CancellationToken.None);

        Assert.Equal(RepositoryWriteStatus.DuplicateInventoryNumber, result.Status);
        Assert.Null(result.Equipment);
        Assert.Equal(40, (await repository.GetAllRecordsAsync()).Count);
    }

    [Fact]
    public async Task UpdateAsync_CurrentVersionAndOwnInventoryNumber_IncrementsVersionAndSaves()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0034Id, CancellationToken.None);
        var changed = current! with { Name = "Telefon po další úpravě", UpdatedAt = ChangedAt };

        var result = await repository.UpdateAsync(changed, 7, CancellationToken.None);

        Assert.Equal(RepositoryWriteStatus.Success, result.Status);
        Assert.NotNull(result.Equipment);
        Assert.Equal(8, result.Equipment.Version);
        Assert.Equal(ChangedAt, result.Equipment.UpdatedAt);
        Assert.Equal("Telefon po další úpravě", result.Equipment.Name);
        Assert.Equal("INV-0034", result.Equipment.InventoryNumber);

        var reloaded = await directory.CreateLoadedEquipmentRepositoryAsync();
        Assert.Equal(result.Equipment, await reloaded.GetByIdAsync(Inv0034Id, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_NewUnusedInventoryNumber_Succeeds()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0033Id, CancellationToken.None);

        var result = await repository.UpdateAsync(current! with { InventoryNumber = "INV-0501" }, 1, CancellationToken.None);

        Assert.Equal(RepositoryWriteStatus.Success, result.Status);
        Assert.Equal("INV-0501", result.Equipment!.InventoryNumber);
    }

    [Fact]
    public async Task UpdateAsync_TwoUpdatesInRow_IncrementVersionEachTime()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0033Id, CancellationToken.None);

        var first = await repository.UpdateAsync(current! with { Note = "první" }, 1, CancellationToken.None);
        var second = await repository.UpdateAsync(first.Equipment! with { Note = "druhá" }, 2, CancellationToken.None);

        Assert.Equal(3, second.Equipment!.Version);
    }

    [Fact]
    public async Task UpdateAsync_StaleVersion_ReturnsVersionConflictAndKeepsRecord()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0034Id, CancellationToken.None);

        var result = await repository.UpdateAsync(current! with { Name = "Přepsáno" }, 1, CancellationToken.None);

        Assert.Equal(RepositoryWriteStatus.VersionConflict, result.Status);
        Assert.Equal(current, await repository.GetByIdAsync(Inv0034Id, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsNotFound()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var result = await repository.UpdateAsync(CreateEquipment("INV-0500"), 1, CancellationToken.None);

        Assert.Equal(RepositoryWriteStatus.NotFound, result.Status);
    }

    [Theory]
    [InlineData("INV-0001")]
    [InlineData("INV-0900")]
    public async Task UpdateAsync_InventoryNumberOfAnotherRecord_ReturnsDuplicate(string inventoryNumber)
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0002Id, CancellationToken.None);

        var result = await repository.UpdateAsync(
            current! with { InventoryNumber = inventoryNumber }, 1, CancellationToken.None);

        Assert.Equal(RepositoryWriteStatus.DuplicateInventoryNumber, result.Status);
        Assert.Equal(current, await repository.GetByIdAsync(Inv0002Id, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_SoftDelete_StoresDeletedFlagAndTime()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0033Id, CancellationToken.None);

        var result = await repository.UpdateAsync(
            current! with { IsDeleted = true, DeletedAt = ChangedAt }, 1, CancellationToken.None);

        var reloaded = await directory.CreateLoadedEquipmentRepositoryAsync();
        var stored = await reloaded.GetByIdAsync(Inv0033Id, CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.True(stored!.IsDeleted);
        Assert.Equal(ChangedAt, stored.DeletedAt);
    }

    [Fact]
    public async Task UpdateAsync_WriteFails_KeepsFileAndMemoryUnchanged()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0033Id, CancellationToken.None);
        var originalJson = await File.ReadAllTextAsync(directory.EquipmentFilePath);
        // A directory in place of the temp file makes creating the temp file fail on every OS.
        Directory.CreateDirectory(directory.EquipmentFilePath + ".tmp");

        await Assert.ThrowsAnyAsync<Exception>(
            () => repository.UpdateAsync(current! with { Name = "Neuloženo" }, 1, CancellationToken.None));

        Assert.Equal(originalJson, await File.ReadAllTextAsync(directory.EquipmentFilePath));
        Assert.Equal(current, await repository.GetByIdAsync(Inv0033Id, CancellationToken.None));
    }

    [Fact]
    public async Task AddAsync_ManyParallelRequestsWithSameInventoryNumber_ExactlyOneSucceeds()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var tasks = Enumerable.Range(0, 20)
            .Select(index => Task.Run(() => repository.AddAsync(CreateEquipment("INV-0600"), CancellationToken.None)));
        var results = await Task.WhenAll(tasks);

        Assert.Single(results, result => result.IsSuccess);
        Assert.All(
            results.Where(result => !result.IsSuccess),
            result => Assert.Equal(RepositoryWriteStatus.DuplicateInventoryNumber, result.Status));
        AssertFileIsValidJsonWithCount(directory.EquipmentFilePath, 41);
    }

    [Fact]
    public async Task UpdateAsync_ManyParallelRequestsWithSameVersion_ExactlyOneSucceeds()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var current = await repository.GetByIdAsync(Inv0034Id, CancellationToken.None);

        var tasks = Enumerable.Range(0, 20)
            .Select(index => Task.Run(
                () => repository.UpdateAsync(current! with { Note = $"Úprava {index}" }, 7, CancellationToken.None)));
        var results = await Task.WhenAll(tasks);

        Assert.Single(results, result => result.IsSuccess);
        Assert.All(
            results.Where(result => !result.IsSuccess),
            result => Assert.Equal(RepositoryWriteStatus.VersionConflict, result.Status));
        Assert.Equal(8, (await repository.GetByIdAsync(Inv0034Id, CancellationToken.None))!.Version);
        AssertFileIsValidJsonWithCount(directory.EquipmentFilePath, 40);
    }

    [Fact]
    public async Task AddAsync_ManyParallelRequestsWithDifferentNumbers_AllSucceedAndAreSaved()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var repository = await directory.CreateLoadedEquipmentRepositoryAsync();

        var tasks = Enumerable.Range(0, 20)
            .Select(index => Task.Run(
                () => repository.AddAsync(CreateEquipment($"INV-07{index:D2}"), CancellationToken.None)));
        var results = await Task.WhenAll(tasks);

        Assert.All(results, result => Assert.True(result.IsSuccess));
        AssertFileIsValidJsonWithCount(directory.EquipmentFilePath, 60);
        Assert.False(File.Exists(directory.EquipmentFilePath + ".tmp"));
    }

    private static void AssertFileIsValidJsonWithCount(string path, int expectedCount)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Equal(expectedCount, document.RootElement.GetArrayLength());
    }

    private static Equipment CreateEquipment(string inventoryNumber)
    {
        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            InventoryNumber = inventoryNumber,
            Name = "Testovací monitor",
            CategoryId = NotebookCategoryId,
            Status = EquipmentStatus.InStock,
            PurchaseDate = new DateOnly(2026, 1, 10),
            PurchasePrice = 5000m
        };
        return equipment;
    }
}
