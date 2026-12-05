using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.IntegrationTests.Infrastructure;

namespace EquipmentRegistry.IntegrationTests;

public class NextInventoryNumberTests() : ApiTestBase(BaseDataSetPath)
{
    [Fact]
    public async Task GetNextInventoryNumber_BaseData_ReturnsNumberAfterHighestIncludingCancelled()
    {
        using var response = await Client.GetAsync("/api/equipment/next-inventory-number");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var propertyNames = document.RootElement.EnumerateObject().Select(property => property.Name).ToList();
        Assert.Equal(["inventoryNumber"], propertyNames);
        Assert.Equal("INV-0901", document.RootElement.GetProperty("inventoryNumber").GetString());
    }

    [Fact]
    public async Task GetNextInventoryNumber_AfterCreatingHigherNumber_ReturnsNumberAfterIt()
    {
        var request = new SaveEquipmentRequest
        {
            InventoryNumber = "INV-0950",
            Name = "Notebook Dell Latitude 5450",
            CategoryId = TestDataIds.NotebookCategoryId,
            Status = EquipmentStatus.InStock,
            PurchaseDate = new DateOnly(2026, 11, 20),
            PurchasePrice = 5490.5m
        };
        using var createResponse = await Client.PostAsJsonAsync("/api/equipment", request);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var nextNumber = await Client.GetFromJsonAsync<NextInventoryNumberDto>("/api/equipment/next-inventory-number");

        Assert.NotNull(nextNumber);
        Assert.Equal("INV-0951", nextNumber.InventoryNumber);
    }
}
