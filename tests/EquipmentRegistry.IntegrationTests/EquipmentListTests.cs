using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegistry.IntegrationTests;

public class EquipmentListTests() : ApiTestBase(BaseDataSetPath)
{
    [Fact]
    public async Task GetList_WithoutFilter_ReturnsFirstPageOfActiveRecords()
    {
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment");

        Assert.NotNull(page);
        Assert.Equal(37, page.TotalCount);
        Assert.Equal(1, page.Page);
        Assert.Equal(10, page.PageSize);
        Assert.Equal(10, page.Items.Count);
        Assert.All(page.Items, item => Assert.False(item.IsDeleted));
    }

    // The client builds its URLs with EquipmentQuery.ToQueryString, so the server must bind every parameter back.
    [Fact]
    public async Task GetList_QueryStringBuiltByClient_IsBoundByServer()
    {
        var query = new EquipmentQuery
        {
            Page = 2,
            PageSize = 3,
            Status = EquipmentStatus.Assigned,
            IncludeDeleted = true,
            SortBy = EquipmentSortColumn.Name,
            SortDir = SortDirection.Descending
        };

        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>($"/api/equipment?{query.ToQueryString()}");

        Assert.NotNull(page);
        Assert.Equal(2, page.Page);
        Assert.Equal(3, page.PageSize);
        Assert.Equal(17, page.TotalCount);
        Assert.All(page.Items, item => Assert.Equal(EquipmentStatus.Assigned, item.Status));
        var names = page.Items.Select(item => item.Name).ToList();
        Assert.Equal(names.OrderDescending(CzechComparer.Instance), names);
    }

    [Fact]
    public async Task GetList_WithIncludeDeleted_ReturnsAllRecords()
    {
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment?includeDeleted=true");

        Assert.NotNull(page);
        Assert.Equal(40, page.TotalCount);
    }

    [Fact]
    public async Task GetList_Always_ReturnsCamelCaseContractWithStatusAsText()
    {
        using var response = await Client.GetAsync("/api/equipment?search=INV-0001");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var root = document.RootElement;
        var propertyNames = root.EnumerateObject().Select(property => property.Name).ToList();
        Assert.Equal(["items", "totalCount", "page", "pageSize"], propertyNames);
        var item = root.GetProperty("items")[0];
        Assert.Equal("INV-0001", item.GetProperty("inventoryNumber").GetString());
        Assert.Equal("Assigned", item.GetProperty("status").GetString());
    }

    [Fact]
    public async Task GetList_WithSearchWithoutDiacritics_FindsCzechName()
    {
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment?search=ctecka");

        Assert.NotNull(page);
        Assert.Contains(page.Items, item => item.Name.StartsWith("Čtečka čárových kódů", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetList_SortedByName_UsesCzechOrder()
    {
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment?sortBy=Name&pageSize=100");

        Assert.NotNull(page);
        var names = page.Items.Select(item => item.Name).ToList();
        var hp = IndexOfNameStartingWith(names, "HP ");
        var huawei = IndexOfNameStartingWith(names, "Huawei");
        var smartwatch = IndexOfNameStartingWith(names, "Chytré hodinky");
        var barcodeReader = IndexOfNameStartingWith(names, "Čtečka");
        var dell = IndexOfNameStartingWith(names, "Dell");
        var samsung = IndexOfNameStartingWith(names, "Samsung");
        var lockName = IndexOfNameStartingWith(names, "Šroubovací");
        var tablet = IndexOfNameStartingWith(names, "Tablet");
        var cableOrganizer = IndexOfNameStartingWith(names, "Žehlička");
        Assert.True(hp < huawei && huawei < smartwatch, "Ch must sort after H.");
        Assert.True(barcodeReader < dell, "Č must sort between C and D.");
        Assert.True(samsung < lockName && lockName < tablet, "Š must sort between S and T.");
        Assert.Equal(names.Count - 1, cableOrganizer);
    }

    [Fact]
    public async Task GetList_WithLowercaseSortParameters_SortsDescending()
    {
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment?sortBy=name&sortDir=descending");

        Assert.NotNull(page);
        Assert.StartsWith("Žehlička", page.Items[0].Name, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetList_WithUnknownSortDirection_ReturnsValidationProblem()
    {
        using var response = await Client.GetAsync("/api/equipment?sortDir=desc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task GetById_WithExistingId_ReturnsDetail()
    {
        var detail = await Client.GetFromJsonAsync<EquipmentDetailDto>($"/api/equipment/{TestDataIds.Inv0034Id}");

        Assert.NotNull(detail);
        Assert.Equal("INV-0034", detail.InventoryNumber);
        Assert.Equal(7, detail.Version);
    }

    [Fact]
    public async Task GetById_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var response = await Client.GetAsync($"/api/equipment/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(404, problem.Status);
        Assert.Equal(ErrorMessages.EquipmentNotFound, problem.Title);
    }

    private static int IndexOfNameStartingWith(List<string> names, string prefix)
    {
        var index = names.FindIndex(name => name.StartsWith(prefix, StringComparison.Ordinal));
        Assert.True(index >= 0, $"No name starts with '{prefix}'.");
        return index;
    }
}
