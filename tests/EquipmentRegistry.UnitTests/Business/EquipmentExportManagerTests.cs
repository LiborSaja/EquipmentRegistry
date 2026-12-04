using System.Text;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.UnitTests.Business;

public class EquipmentExportManagerTests
{
    private const string ExpectedHeader =
        "Inventární číslo;Název;Kategorie;Stav;Přiděleno;Datum přidělení;Datum pořízení;Pořizovací cena;Záruka do;Poznámka;Zrušeno";

    [Fact]
    public async Task ExportCsvAsync_DefaultQuery_StartsWithBomAndHeaderAndContainsAllActiveRecords()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var file = await context.ExportManager.ExportCsvAsync(new EquipmentQuery(), CancellationToken.None);

        Assert.Equal([0xEF, 0xBB, 0xBF], file.Content.Take(3));
        var lines = ReadLines(file);
        Assert.Equal(ExpectedHeader, lines[0]);
        Assert.Equal(38, lines.Count);
    }

    [Fact]
    public async Task ExportCsvAsync_AnyQuery_UsesCompanyTodayInFileName()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var file = await context.ExportManager.ExportCsvAsync(new EquipmentQuery(), CancellationToken.None);

        Assert.Equal("vybaveni-2026-12-03.csv", file.FileName);
    }

    [Fact]
    public async Task ExportCsvAsync_PriceWithCents_WritesCzechValues()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var file = await context.ExportManager.ExportCsvAsync(new EquipmentQuery { Search = "INV-0033" }, CancellationToken.None);

        var lines = ReadLines(file);
        Assert.Equal("INV-0033;Monitor s cenou s haléři;Monitor;Skladem;;;19. 9. 2026;4567,89;;;Ne", lines[1]);
    }

    [Fact]
    public async Task ExportCsvAsync_AssignedRecord_WritesStatusLabelEmployeeAndDates()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var file = await context.ExportManager.ExportCsvAsync(new EquipmentQuery { Search = "INV-0001" }, CancellationToken.None);

        var lines = ReadLines(file);
        Assert.Equal(
            "INV-0001;Lenovo ThinkPad T14 Gen 5;Notebook;Přiděleno;Jana Nováková;19. 10. 2025;9. 10. 2025;32990,00;9. 10. 2028;Včetně originální nabíječky a brašny.;Ne",
            lines[1]);
    }

    [Fact]
    public async Task ExportCsvAsync_SearchWithoutDiacritics_ExportsOnlyMatchingRecord()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var file = await context.ExportManager.ExportCsvAsync(new EquipmentQuery { Search = "ctecka" }, CancellationToken.None);

        var lines = ReadLines(file);
        Assert.Equal(2, lines.Count);
        Assert.StartsWith("INV-0019;Čtečka čárových kódů Zebra DS2208;Čtečka;Skladem;", lines[1]);
    }

    [Fact]
    public async Task ExportCsvAsync_IncludeDeleted_MarksDeletedRecords()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var file = await context.ExportManager.ExportCsvAsync(
            new EquipmentQuery { IncludeDeleted = true, Search = "INV-0036" }, CancellationToken.None);

        var lines = ReadLines(file);
        Assert.EndsWith(";Ano", lines[1]);
    }

    [Fact]
    public async Task ExportCsvAsync_SameQueryAsList_ExportsSameRecordsInSameOrderWithoutPaging()
    {
        using var context = await BusinessTestContext.CreateAsync();
        var query = new EquipmentQuery
        {
            IncludeDeleted = true,
            SortBy = EquipmentSortColumn.Name,
            SortDir = SortDirection.Descending,
            Page = 2,
            PageSize = EquipmentLimits.MaxPageSize
        };

        var file = await context.ExportManager.ExportCsvAsync(query, CancellationToken.None);
        query.Page = 1;
        var list = await context.EquipmentManager.GetListAsync(query, CancellationToken.None);

        var exportedNumbers = ReadLines(file).Skip(1).Select(line => line.Split(';')[0]);
        Assert.Equal(list.Items.Select(item => item.InventoryNumber), exportedNumbers);
        Assert.Equal(40, list.TotalCount);
    }

    // The trailing line end produces an empty last element, which is dropped.
    private static List<string> ReadLines(ExportFileDto file)
    {
        var text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetString(file.Content, 3, file.Content.Length - 3);
        var lines = text.Split("\r\n").ToList();
        Assert.Equal(string.Empty, lines[^1]);
        lines.RemoveAt(lines.Count - 1);
        return lines;
    }
}
