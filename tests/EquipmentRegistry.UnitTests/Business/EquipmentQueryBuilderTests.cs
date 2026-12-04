using EquipmentRegistry.Business.Queries;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.UnitTests.Business;

public class EquipmentQueryBuilderTests
{
    [Fact]
    public async Task Apply_DefaultQuery_ReturnsActiveRecordsSortedByInventoryNumber()
    {
        var result = await ApplyAsync(new EquipmentQuery());

        Assert.Equal(37, result.Count);
        Assert.DoesNotContain(result, item => item.IsDeleted);
        Assert.Equal("INV-0001", result[0].InventoryNumber);
        Assert.Equal("INV-0040", result[^1].InventoryNumber);
    }

    [Fact]
    public async Task Apply_IncludeDeleted_ReturnsAllRecords()
    {
        var result = await ApplyAsync(new EquipmentQuery { IncludeDeleted = true });

        Assert.Equal(40, result.Count);
        Assert.Equal("INV-0900", result[^1].InventoryNumber);
    }

    [Theory]
    [InlineData("ctecka")]
    [InlineData("ČTEČKA")]
    [InlineData("  čárových ")]
    public async Task Apply_SearchWithoutDiacriticsOrCase_FindsBarcodeReader(string search)
    {
        var result = await ApplyAsync(new EquipmentQuery { Search = search });

        var item = Assert.Single(result);
        Assert.Equal("INV-0019", item.InventoryNumber);
    }

    [Fact]
    public async Task Apply_SearchByLowerCaseInventoryNumber_FindsRecord()
    {
        var result = await ApplyAsync(new EquipmentQuery { Search = "inv-0001" });

        var item = Assert.Single(result);
        Assert.Equal("INV-0001", item.InventoryNumber);
    }

    [Fact]
    public async Task Apply_SearchMatchingNoRecord_ReturnsEmpty()
    {
        var result = await ApplyAsync(new EquipmentQuery { Search = "neexistuje" });

        Assert.Empty(result);
    }

    [Fact]
    public async Task Apply_SearchDeletedRecordWithoutIncludeDeleted_ReturnsEmpty()
    {
        var result = await ApplyAsync(new EquipmentQuery { Search = "INV-0900" });

        Assert.Empty(result);
    }

    [Fact]
    public async Task Apply_FilterByCategory_ReturnsOnlyThatCategory()
    {
        var result = await ApplyAsync(new EquipmentQuery { CategoryId = BusinessTestContext.MonitorCategoryId });

        Assert.Equal(8, result.Count);
        Assert.All(result, item => Assert.Equal(BusinessTestContext.MonitorCategoryId, item.CategoryId));
    }

    [Fact]
    public async Task Apply_FilterByStatus_ReturnsOnlyThatStatus()
    {
        var result = await ApplyAsync(new EquipmentQuery { Status = EquipmentStatus.Assigned });

        Assert.Equal(17, result.Count);
        Assert.All(result, item => Assert.Equal(EquipmentStatus.Assigned, item.Status));
    }

    [Fact]
    public async Task Apply_CombinedFilters_ReturnsIntersection()
    {
        var query = new EquipmentQuery
        {
            Search = "dell",
            CategoryId = BusinessTestContext.MonitorCategoryId,
            Status = EquipmentStatus.InStock
        };

        var result = await ApplyAsync(query);

        var item = Assert.Single(result);
        Assert.Equal("INV-0006", item.InventoryNumber);
    }

    [Fact]
    public async Task Apply_SortByName_UsesCzechOrder()
    {
        var result = await ApplyAsync(new EquipmentQuery { SortBy = EquipmentSortColumn.Name });

        string[] expectedOrder =
        [
            "Apple Magic Keyboard",
            "Čtečka čárových kódů Zebra DS2208",
            "Dell Latitude 7450",
            "HP EliteBook 840 G11",
            "Huawei MatePad 11",
            "Chytré hodinky Garmin Venu 3",
            "iPad Air 11\"",
            "Samsung ViewFinity S8",
            "Šroubovací zámek Kensington",
            "Tablet se zárukou již prošlou",
            "Žehlička na kabely (organizér)"
        ];
        var names = result.Select(item => item.Name).Where(name => expectedOrder.Contains(name)).ToArray();
        Assert.Equal(expectedOrder, names);
        Assert.Equal("Žehlička na kabely (organizér)", result[^1].Name);
    }

    [Theory]
    [InlineData(SortDirection.Ascending)]
    [InlineData(SortDirection.Descending)]
    public async Task Apply_SortByNameWithSameNames_SortsByInventoryNumberAscending(SortDirection direction)
    {
        var result = await ApplyAsync(new EquipmentQuery { SortBy = EquipmentSortColumn.Name, SortDir = direction });

        var sameName = result.Where(item => item.Name == "Dell U2724D").Select(item => item.InventoryNumber).ToArray();
        Assert.Equal(["INV-0005", "INV-0006"], sameName);
    }

    [Fact]
    public async Task Apply_SortByNameDescending_ReversesOrder()
    {
        var result = await ApplyAsync(new EquipmentQuery { SortBy = EquipmentSortColumn.Name, SortDir = SortDirection.Descending });

        Assert.Equal("Žehlička na kabely (organizér)", result[0].Name);
        Assert.Equal("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", result[^1].Name);
    }

    [Fact]
    public async Task Apply_SortByInventoryNumberDescending_StartsWithHighestNumber()
    {
        var query = new EquipmentQuery
        {
            IncludeDeleted = true,
            SortBy = EquipmentSortColumn.InventoryNumber,
            SortDir = SortDirection.Descending
        };

        var result = await ApplyAsync(query);

        Assert.Equal("INV-0900", result[0].InventoryNumber);
        Assert.Equal("INV-0001", result[^1].InventoryNumber);
    }

    [Fact]
    public async Task Apply_SortByCategory_UsesDisplayedCategoryNameInCzechOrder()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var categoryNames = await context.GetCategoryNamesAsync();
        var items = await context.EquipmentRepository.GetAllAsync(CancellationToken.None);

        var result = EquipmentQueryBuilder.Apply(items, categoryNames, new EquipmentQuery { SortBy = EquipmentSortColumn.Category });

        var categoryOrder = result.Select(item => categoryNames[item.CategoryId]).Distinct().ToArray();
        Assert.Equal(
            ["Čtečka", "Dokovací stanice", "Chytré hodinky", "Mobilní telefon", "Monitor", "Notebook", "Příslušenství", "Tablet"],
            categoryOrder);
        Assert.Equal(["INV-0014", "INV-0015", "INV-0030"], result.Skip(1).Take(3).Select(item => item.InventoryNumber));
    }

    [Fact]
    public async Task Apply_SortByStatus_UsesLogicalOrder()
    {
        var result = await ApplyAsync(new EquipmentQuery { SortBy = EquipmentSortColumn.Status });

        var statusOrder = result.Select(item => item.Status).Distinct().ToArray();
        Assert.Equal([EquipmentStatus.InStock, EquipmentStatus.Assigned, EquipmentStatus.InRepair, EquipmentStatus.Retired], statusOrder);
        Assert.Equal("INV-0003", result[0].InventoryNumber);
    }

    [Fact]
    public async Task Apply_SortByStatusDescending_StartsWithRetired()
    {
        var result = await ApplyAsync(new EquipmentQuery { SortBy = EquipmentSortColumn.Status, SortDir = SortDirection.Descending });

        Assert.Equal(["INV-0011", "INV-0030"], result.Take(2).Select(item => item.InventoryNumber));
    }

    [Fact]
    public async Task Apply_SortByAssignedTo_SortsNamesInCzechOrderAndPutsUnassignedLast()
    {
        var result = await ApplyAsync(new EquipmentQuery { SortBy = EquipmentSortColumn.AssignedTo });

        Assert.Equal("Eva Veselá", result[0].AssignedTo);
        Assert.Equal(17, result.TakeWhile(item => item.AssignedTo is not null).Count());
        Assert.All(result.Skip(17), item => Assert.Null(item.AssignedTo));
        var janaNovakova = result.Where(item => item.AssignedTo == "Jana Nováková").Select(item => item.InventoryNumber);
        Assert.Equal(["INV-0001", "INV-0005", "INV-0014"], janaNovakova);
        Assert.Equal("Tomáš Černý", result[16].AssignedTo);
    }

    [Fact]
    public async Task Apply_SortByAssignedToDescending_KeepsUnassignedLast()
    {
        var result = await ApplyAsync(new EquipmentQuery { SortBy = EquipmentSortColumn.AssignedTo, SortDir = SortDirection.Descending });

        Assert.Equal("Tomáš Černý", result[0].AssignedTo);
        Assert.Equal("Eva Veselá", result[16].AssignedTo);
        Assert.All(result.Skip(17), item => Assert.Null(item.AssignedTo));
        Assert.Equal("INV-0003", result[17].InventoryNumber);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    public void NormalizePage_Value_ReturnsValidPage(int page, int expected)
    {
        var result = EquipmentQueryBuilder.NormalizePage(page);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(1, 1)]
    [InlineData(EquipmentLimits.MaxPageSize, EquipmentLimits.MaxPageSize)]
    [InlineData(0, EquipmentLimits.DefaultPageSize)]
    [InlineData(-1, EquipmentLimits.DefaultPageSize)]
    [InlineData(1000, EquipmentLimits.MaxPageSize)]
    public void NormalizePageSize_Value_ReturnsValidPageSize(int pageSize, int expected)
    {
        var result = EquipmentQueryBuilder.NormalizePageSize(pageSize);

        Assert.Equal(expected, result);
    }

    private static async Task<IReadOnlyList<Equipment>> ApplyAsync(EquipmentQuery query)
    {
        using var context = await BusinessTestContext.CreateAsync();
        var categoryNames = await context.GetCategoryNamesAsync();
        var items = await context.EquipmentRepository.GetAllAsync(CancellationToken.None);

        var result = EquipmentQueryBuilder.Apply(items, categoryNames, query);
        return result;
    }
}
