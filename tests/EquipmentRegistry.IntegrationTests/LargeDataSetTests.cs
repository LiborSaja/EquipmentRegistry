using System.Net;
using System.Net.Http.Json;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.IntegrationTests.Infrastructure;

namespace EquipmentRegistry.IntegrationTests;

public class LargeDataSetTests() : ApiTestBase(LargeDataSetPath)
{
    [Fact]
    public async Task GetList_WithPageSize10_Returns949ActiveRecordsOn95Pages()
    {
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment?pageSize=10");

        Assert.NotNull(page);
        Assert.Equal(949, page.TotalCount);
        Assert.Equal(95, page.TotalPages);
    }

    [Fact]
    public async Task GetList_Page50SortedByName_ReturnsFullPage()
    {
        using var response = await Client.GetAsync("/api/equipment?page=50&pageSize=10&sortBy=Name");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResult<EquipmentListItemDto>>();
        Assert.NotNull(page);
        Assert.Equal(50, page.Page);
        Assert.Equal(10, page.Items.Count);
    }
}
