using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.UnitTests.Common;

public class SaveEquipmentRequestTests
{
    [Fact]
    public void Normalized_TextsWithWhitespace_TrimsTextsAndStoresEmptyOptionalTextsAsNull()
    {
        var request = new SaveEquipmentRequest
        {
            InventoryNumber = "  INV-0042 ",
            Name = "  Monitor  ",
            AssignedTo = "   ",
            Note = " poznámka ",
            Status = EquipmentStatus.InStock
        };

        var normalized = request.Normalized();

        Assert.Equal("INV-0042", normalized.InventoryNumber);
        Assert.Equal("Monitor", normalized.Name);
        Assert.Null(normalized.AssignedTo);
        Assert.Equal("poznámka", normalized.Note);
        Assert.Equal(EquipmentStatus.InStock, normalized.Status);
    }

    [Fact]
    public void Normalized_MissingInventoryNumber_ReturnsEmptyString()
    {
        var normalized = new SaveEquipmentRequest().Normalized();

        Assert.Equal(string.Empty, normalized.InventoryNumber);
    }

    [Fact]
    public void Equality_SameValuesAfterNormalizing_AreEqual()
    {
        var original = new SaveEquipmentRequest { Name = "Monitor", PurchasePrice = 1500m, Note = null };
        var edited = new SaveEquipmentRequest { Name = " Monitor ", PurchasePrice = 1500.00m, Note = "" };

        Assert.Equal(original.Normalized(), edited.Normalized());
    }

    [Fact]
    public void Equality_DifferentValue_AreNotEqual()
    {
        var original = new SaveEquipmentRequest { Name = "Monitor" };
        var edited = new SaveEquipmentRequest { Name = "Monitor 2" };

        Assert.NotEqual(original.Normalized(), edited.Normalized());
    }
}
