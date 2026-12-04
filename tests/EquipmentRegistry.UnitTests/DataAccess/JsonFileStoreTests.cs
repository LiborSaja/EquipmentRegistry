using System.Text.Json;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.DataAccess.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace EquipmentRegistry.UnitTests.DataAccess;

public class JsonFileStoreTests
{
    private readonly JsonFileStore _fileStore = new(NullLogger<JsonFileStore>.Instance);

    [Fact]
    public async Task WriteAsync_BaseDataSet_WritesSameJsonAsOriginalFile()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var items = await _fileStore.ReadAsync<List<Equipment>>(directory.EquipmentFilePath, CancellationToken.None);
        var originalJson = await File.ReadAllTextAsync(directory.EquipmentFilePath);
        var outputPath = Path.Combine(directory.DirectoryPath, "output.json");

        await _fileStore.WriteAsync(outputPath, items, CancellationToken.None);

        var writtenJson = await File.ReadAllTextAsync(outputPath);
        Assert.Equal(Normalize(originalJson), Normalize(writtenJson));
    }

    [Fact]
    public async Task WriteAsync_ThenReadAsync_ReturnsEqualData()
    {
        using var directory = TestDataDirectory.CreateEmpty();
        var path = Path.Combine(directory.DirectoryPath, "equipment.json");
        List<Equipment> items = [CreateEquipment()];

        await _fileStore.WriteAsync(path, items, CancellationToken.None);
        var readItems = await _fileStore.ReadAsync<List<Equipment>>(path, CancellationToken.None);

        Assert.Equal(items, readItems);
    }

    [Fact]
    public async Task WriteAsync_Equipment_WritesExpectedJsonFormat()
    {
        using var directory = TestDataDirectory.CreateEmpty();
        var path = Path.Combine(directory.DirectoryPath, "equipment.json");

        await _fileStore.WriteAsync(path, new List<Equipment> { CreateEquipment() }, CancellationToken.None);

        var json = await File.ReadAllTextAsync(path);
        Assert.Contains("\"inventoryNumber\": \"INV-0123\"", json);
        Assert.Contains("\"status\": \"Assigned\"", json);
        Assert.Contains("\"assignedTo\": \"Řehoř Čížek\"", json);
        Assert.Contains("\"assignedDate\": \"2026-03-05\"", json);
        Assert.Contains("\"purchasePrice\": 1234.50", json);
        Assert.Contains("\"warrantyUntil\": null", json);
        Assert.Contains("\"deletedAt\": \"2026-04-01T12:30:00+00:00\"", json);
        Assert.DoesNotContain("\r\n", json);
    }

    [Fact]
    public async Task WriteAsync_ValidData_LeavesNoTempFile()
    {
        using var directory = TestDataDirectory.CreateEmpty();
        var path = Path.Combine(directory.DirectoryPath, "equipment.json");

        await _fileStore.WriteAsync(path, new List<Equipment> { CreateEquipment() }, CancellationToken.None);

        Assert.True(File.Exists(path));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public async Task WriteAsync_SerializationFails_KeepsOriginalFileAndDeletesTempFile()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var originalJson = await File.ReadAllTextAsync(directory.EquipmentFilePath);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _fileStore.WriteAsync(directory.EquipmentFilePath, new UnserializableData(), CancellationToken.None));

        Assert.Equal(originalJson, await File.ReadAllTextAsync(directory.EquipmentFilePath));
        Assert.False(File.Exists(directory.EquipmentFilePath + ".tmp"));
    }

    [Fact]
    public async Task DeleteLeftoverTempFile_TempFileExists_DeletesOnlyTempFile()
    {
        using var directory = TestDataDirectory.CreateWithBaseData();
        var tempPath = directory.EquipmentFilePath + ".tmp";
        await File.WriteAllTextAsync(tempPath, "[ { \"half-written");

        _fileStore.DeleteLeftoverTempFile(directory.EquipmentFilePath);

        Assert.False(File.Exists(tempPath));
        Assert.True(File.Exists(directory.EquipmentFilePath));
    }

    [Fact]
    public void SerializerOptions_ParsesDataFileFormat()
    {
        var json = "{ \"status\": \"InRepair\", \"purchaseDate\": \"2026-01-31\", \"purchasePrice\": 4567.89 }";

        var equipment = JsonSerializer.Deserialize<Equipment>(json, JsonFileStore.SerializerOptions);

        Assert.NotNull(equipment);
        Assert.Equal(EquipmentStatus.InRepair, equipment.Status);
        Assert.Equal(new DateOnly(2026, 1, 31), equipment.PurchaseDate);
        Assert.Equal(4567.89m, equipment.PurchasePrice);
    }

    private static string Normalize(string json)
    {
        var normalized = json.ReplaceLineEndings("\n").TrimEnd();
        return normalized;
    }

    private static Equipment CreateEquipment()
    {
        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            InventoryNumber = "INV-0123",
            Name = "Čtečka čárových kódů",
            CategoryId = Guid.NewGuid(),
            Status = EquipmentStatus.Assigned,
            AssignedTo = "Řehoř Čížek",
            AssignedDate = new DateOnly(2026, 3, 5),
            PurchaseDate = new DateOnly(2026, 3, 1),
            PurchasePrice = 1234.50m,
            WarrantyUntil = null,
            Note = "Poznámka – s diakritikou",
            IsDeleted = true,
            DeletedAt = new DateTimeOffset(2026, 4, 1, 12, 30, 0, TimeSpan.Zero),
            Version = 3,
            UpdatedAt = new DateTimeOffset(2026, 4, 1, 12, 30, 0, TimeSpan.Zero)
        };
        return equipment;
    }

    private sealed class UnserializableData
    {
        public string Value
        {
            get
            {
                throw new InvalidOperationException("Simulated serialization failure.");
            }
        }
    }
}
