using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.E2ETests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace EquipmentRegistry.E2ETests;

// The main scenario from the README in a real browser: list → new record with a validation error →
// fix and save → search → edit → close with unsaved changes → cancel → show cancelled → restore.
public class MainScenarioTests(AppFixture fixture) : IClassFixture<AppFixture>
{
    // Not in the data set, so the new record cannot collide with an existing one.
    private const string InventoryNumber = "INV-9876";
    private const string ExistingInventoryNumber = "INV-0001";
    private const string Name = "Testovací monitor";
    private const string EditedName = "Testovací monitor upravený";
    private const string UnsavedName = "Neuložený název";

    // The first load downloads the .NET WebAssembly runtime, which takes much longer than anything else.
    private const float AppLoadTimeout = 60_000;

    [Fact]
    public async Task MainScenario_CreateSearchEditDeleteRestore_Works()
    {
        Assert.Equal(fixture.DataDirectory, fixture.ServerDataDirectory);
        await using var context = await fixture.Browser.NewContextAsync();
        var page = await context.NewPageAsync();

        await OpenListAsync(page);
        await CreateWithValidationErrorThenFixAsync(page);
        await SearchAsync(page);
        await EditAsync(page);
        await CloseWithUnsavedChangesAsync(page);
        await DeleteAsync(page);
        await ShowDeletedAsync(page);
        await RestoreAsync(page);

        var savedData = await File.ReadAllTextAsync(Path.Combine(fixture.DataDirectory, "equipment.json"));
        Assert.Contains(InventoryNumber, savedData);
    }

    private async Task OpenListAsync(IPage page)
    {
        await page.GotoAsync(fixture.BaseUrl);

        await Expect(page.GetByRole(AriaRole.Table)).ToBeVisibleAsync(new() { Timeout = AppLoadTimeout });
        await Expect(GetTotalCount(page, 37)).ToBeVisibleAsync();
        await Expect(GetBodyRows(page)).ToHaveCountAsync(10);
    }

    private static async Task CreateWithValidationErrorThenFixAsync(IPage page)
    {
        await page.GetByRole(AriaRole.Button, new() { Name = "Nový záznam" }).ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Nový záznam" });
        var inventoryNumber = GetInput(dialog, "Inventární číslo");
        await Expect(inventoryNumber).ToBeFocusedAsync();

        await inventoryNumber.FillAsync(ExistingInventoryNumber);
        await GetInput(dialog, "Název").FillAsync(Name);
        await GetInput(dialog, "Kategorie").SelectOptionAsync(new SelectOptionValue { Label = "Monitor" });
        await GetInput(dialog, "Datum pořízení").FillAsync("2026-01-15");
        await GetInput(dialog, "Pořizovací cena (Kč)").FillAsync("4990.50");
        await ClickSaveAsync(dialog);

        // The duplicate is found by the server; its error is shown at the field and the popup stays open.
        await Expect(GetValidationMessage(inventoryNumber)).ToHaveTextAsync(ErrorMessages.InventoryNumberDuplicate);
        await Expect(inventoryNumber).ToHaveAttributeAsync("aria-invalid", "true");

        await inventoryNumber.FillAsync(InventoryNumber);
        await ClickSaveAsync(dialog);

        await Expect(dialog).ToBeHiddenAsync();
        await Expect(page.GetByText("Záznam byl uložen.")).ToBeVisibleAsync();
        await Expect(GetTotalCount(page, 38)).ToBeVisibleAsync();
    }

    private static async Task SearchAsync(IPage page)
    {
        await page.GetByLabel("Hledat").FillAsync(InventoryNumber);

        await Expect(GetBodyRows(page)).ToHaveCountAsync(1);
        await Expect(GetRow(page)).ToContainTextAsync(Name);
        await Expect(GetTotalCount(page, 1)).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Export CSV" })).ToHaveAttributeAsync(
            "href", $"api/equipment/export?search={InventoryNumber}&sortBy=InventoryNumber&sortDir=Ascending");
    }

    private static async Task EditAsync(IPage page)
    {
        var dialog = await OpenEditDialogAsync(page);
        var name = GetInput(dialog, "Název");
        await Expect(name).ToHaveValueAsync(Name);

        await name.FillAsync(EditedName);
        await ClickSaveAsync(dialog);

        await Expect(dialog).ToBeHiddenAsync();
        await Expect(GetRow(page)).ToContainTextAsync(EditedName);
    }

    private static async Task CloseWithUnsavedChangesAsync(IPage page)
    {
        var dialog = await OpenEditDialogAsync(page);
        var name = GetInput(dialog, "Název");
        await Expect(name).ToHaveValueAsync(EditedName);
        await name.FillAsync(UnsavedName);

        await dialog.GetByRole(AriaRole.Button, new() { Name = "Storno" }).ClickAsync();
        var confirm = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Neuložené změny" });
        await Expect(confirm).ToBeVisibleAsync();

        // Going back keeps the popup with the unsaved value.
        await confirm.GetByRole(AriaRole.Button, new() { Name = "Pokračovat v úpravách" }).ClickAsync();
        await Expect(confirm).ToBeHiddenAsync();
        await Expect(name).ToHaveValueAsync(UnsavedName);

        await dialog.GetByRole(AriaRole.Button, new() { Name = "Storno" }).ClickAsync();
        await confirm.GetByRole(AriaRole.Button, new() { Name = "Zavřít bez uložení" }).ClickAsync();

        await Expect(dialog).ToBeHiddenAsync();
        await Expect(GetRow(page)).ToContainTextAsync(EditedName);
    }

    private static async Task DeleteAsync(IPage page)
    {
        await page.GetByRole(AriaRole.Button, new() { Name = $"Zrušit {InventoryNumber}" }).ClickAsync();
        var confirm = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Zrušit záznam" });
        await Expect(confirm).ToContainTextAsync($"Opravdu zrušit záznam {InventoryNumber}");

        await confirm.GetByRole(AriaRole.Button, new() { Name = "Zrušit záznam", Exact = true }).ClickAsync();

        await Expect(confirm).ToBeHiddenAsync();
        await Expect(page.GetByText("Záznam byl zrušen.")).ToBeVisibleAsync();
        await Expect(GetRow(page)).ToHaveCountAsync(0);
        await Expect(page.GetByText("Žádné záznamy neodpovídají filtru.")).ToBeVisibleAsync();
    }

    private static async Task ShowDeletedAsync(IPage page)
    {
        await page.GetByLabel("Zobrazit zrušené").CheckAsync();

        var row = GetRow(page);
        await Expect(row).ToBeVisibleAsync();
        await Expect(row.GetByRole(AriaRole.Cell).First).ToHaveCSSAsync("text-decoration-line", "line-through");
        await Expect(row.GetByRole(AriaRole.Button, new() { Name = $"Obnovit {InventoryNumber}" })).ToBeVisibleAsync();
    }

    private static async Task RestoreAsync(IPage page)
    {
        var row = GetRow(page);
        await row.GetByRole(AriaRole.Button, new() { Name = $"Obnovit {InventoryNumber}" }).ClickAsync();

        await Expect(page.GetByText("Záznam byl obnoven.")).ToBeVisibleAsync();
        await Expect(row.GetByRole(AriaRole.Cell).First).ToHaveCSSAsync("text-decoration-line", "none");
        await Expect(row.GetByRole(AriaRole.Button, new() { Name = $"Zrušit {InventoryNumber}" })).ToBeVisibleAsync();
    }

    private static async Task<ILocator> OpenEditDialogAsync(IPage page)
    {
        await page.GetByRole(AriaRole.Button, new() { Name = $"Upravit {InventoryNumber}" }).ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Upravit záznam" });

        // The popup focuses the first field once the record is loaded; typing earlier could be lost.
        await Expect(GetInput(dialog, "Inventární číslo")).ToBeFocusedAsync();
        return dialog;
    }

    private static async Task ClickSaveAsync(ILocator dialog)
    {
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Uložit" }).ClickAsync();
    }

    private static ILocator GetInput(ILocator dialog, string label)
    {
        var input = dialog.GetByLabel(label, new() { Exact = true });
        return input;
    }

    // The label, the input and its validation message share one parent element.
    private static ILocator GetValidationMessage(ILocator input)
    {
        var message = input.Locator("xpath=..").Locator(".validation-message");
        return message;
    }

    private static ILocator GetBodyRows(IPage page)
    {
        var rows = page.Locator("tbody").GetByRole(AriaRole.Row);
        return rows;
    }

    private static ILocator GetRow(IPage page)
    {
        var row = GetBodyRows(page).Filter(new() { HasText = InventoryNumber });
        return row;
    }

    private static ILocator GetTotalCount(IPage page, int count)
    {
        var totalCount = page.GetByText($"Celkem záznamů: {count}", new() { Exact = true });
        return totalCount;
    }
}
