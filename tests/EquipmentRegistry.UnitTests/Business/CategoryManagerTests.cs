namespace EquipmentRegistry.UnitTests.Business;

public class CategoryManagerTests
{
    [Fact]
    public async Task GetAllAsync_BaseData_ReturnsCategoriesInCzechOrder()
    {
        using var context = await BusinessTestContext.CreateAsync();

        var categories = await context.CategoryManager.GetAllAsync(CancellationToken.None);

        Assert.Equal(
            ["Čtečka", "Dokovací stanice", "Chytré hodinky", "Mobilní telefon", "Monitor", "Notebook", "Příslušenství", "Tablet"],
            categories.Select(category => category.Name));
        Assert.Equal(BusinessTestContext.NotebookCategoryId, categories.Single(category => category.Name == "Notebook").Id);
    }
}
