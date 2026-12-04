using System.Net.Http.Json;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.IntegrationTests.Infrastructure;

namespace EquipmentRegistry.IntegrationTests;

public class CategoriesTests() : ApiTestBase(BaseDataSetPath)
{
    [Fact]
    public async Task GetAll_Always_ReturnsAllCategoriesInCzechOrder()
    {
        var categories = await Client.GetFromJsonAsync<List<CategoryDto>>("/api/categories");

        Assert.NotNull(categories);
        Assert.Equal(8, categories.Count);
        var names = categories.Select(category => category.Name).ToList();
        var expectedOrder = names.Order(CzechComparer.Instance).ToList();
        Assert.Equal(expectedOrder, names);
        Assert.True(names.IndexOf("Čtečka") < names.IndexOf("Dokovací stanice"), "Č must sort before D.");
        Assert.True(names.IndexOf("Chytré hodinky") > names.IndexOf("Dokovací stanice"), "Ch must sort after H.");
    }
}
