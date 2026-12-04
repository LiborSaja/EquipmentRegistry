using System.Net;
using System.Text;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.IntegrationTests.Infrastructure;

namespace EquipmentRegistry.IntegrationTests;

public class ExportTests() : ApiTestBase(BaseDataSetPath)
{
    [Fact]
    public async Task Export_WithSearch_ReturnsCsvFileWithMatchingRows()
    {
        using var response = await Client.GetAsync("/api/equipment/export?search=ctecka");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("vybaveni-2026-12-03.csv", response.Content.Headers.ContentDisposition?.FileNameStar);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes.Take(3));
        var lines = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith(CsvExportTexts.InventoryNumberHeader + ";", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("INV-0019;Čtečka čárových kódů", lines[1], StringComparison.Ordinal);
    }
}
