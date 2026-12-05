using System.Text.RegularExpressions;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.E2ETests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace EquipmentRegistry.E2ETests;

// The main scenario from the README in a real browser: list → new record with a validation error →
// fix and save → search → edit → close with unsaved changes → cancel → show cancelled → restore.
// On the way it checks the list controls (sorting, column filter, paging, row menu) and that the list
// and the popup fit on a Full HD screen without scrolling.
public class MainScenarioTests(AppFixture fixture) : IClassFixture<AppFixture>
{
    // The highest inventory number in the base data set is INV-0900 (a cancelled record).
    private const string InventoryNumber = "INV-0901";
    private const string AssignedInventoryNumber = "INV-0001";
    private const string Name = "Testovací monitor";
    private const string EditedName = "Testovací monitor upravený";
    private const string UnsavedName = "Neuložený název";

    // Matches any value, so an assertion checks only whether a boolean attribute (e.g. inert) is present.
    private static readonly Regex AnyValue = new(".*");

    // A maximized browser window on a 1920×1080 screen at 100 %.
    private const int FullHdViewportWidth = 1920;
    private const int FullHdViewportHeight = 969;

    // The first load downloads the .NET WebAssembly runtime, which takes much longer than anything else.
    private const float AppLoadTimeout = 60_000;

    [Fact]
    public async Task MainScenario_CreateSearchEditDeleteRestore_Works()
    {
        Assert.Equal(fixture.DataDirectory, fixture.ServerDataDirectory);
        await using var context = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = FullHdViewportWidth, Height = FullHdViewportHeight }
        });
        var page = await context.NewPageAsync();

        await OpenListAsync(page);
        await SortByNameAsync(page);
        await FilterByStatusAsync(page);
        await ChangePagesAsync(page);
        await TryDeleteAssignedAsync(page);
        await OpenAssignedRecordAsync(page);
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
        await AssertPageFitsScreenAsync(page);
    }

    // Three clicks on a column: ascending → descending → back to the default order (inventory number).
    private static async Task SortByNameAsync(IPage page)
    {
        var header = page.GetByRole(AriaRole.Columnheader, new() { Name = "Název" });
        var sortButton = header.GetByRole(AriaRole.Button, new() { Name = "Název" });
        var firstRow = GetBodyRows(page).First;

        await sortButton.ClickAsync();
        await Expect(header).ToHaveAttributeAsync("aria-sort", "ascending");
        await Expect(header).ToContainTextAsync("▲");
        await Expect(firstRow).ToContainTextAsync("AAAAAAAAAA");

        // The 100 characters long name is cut with an ellipsis; the whole name is in the tooltip.
        var nameCell = firstRow.GetByRole(AriaRole.Cell).Nth(2);
        await Expect(nameCell).ToHaveCSSAsync("text-overflow", "ellipsis");
        await Expect(nameCell).ToHaveAttributeAsync("title", new string('A', EquipmentLimits.NameMaxLength));

        await sortButton.ClickAsync();
        await Expect(header).ToHaveAttributeAsync("aria-sort", "descending");
        await Expect(header).ToContainTextAsync("▼");
        await Expect(firstRow).ToContainTextAsync("Žehlička na kabely");

        await sortButton.ClickAsync();
        await Expect(firstRow).ToContainTextAsync(AssignedInventoryNumber);
        await Expect(header).Not.ToContainTextAsync("▼");
        Assert.Null(await header.GetAttributeAsync("aria-sort"));
    }

    private static async Task FilterByStatusAsync(IPage page)
    {
        var funnel = page.GetByRole(AriaRole.Button, new() { Name = "Filtrovat podle stavu" });

        // Escape closes the menu and returns the focus to its button.
        await funnel.ClickAsync();
        var menu = page.GetByRole(AriaRole.Menu, new() { Name = "Filtr stavu" });
        await Expect(menu.GetByRole(AriaRole.Menuitemradio, new() { Name = "Vše" })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(menu).ToBeHiddenAsync();
        await Expect(funnel).ToBeFocusedAsync();

        await funnel.ClickAsync();
        await menu.GetByRole(AriaRole.Menuitemradio, new() { Name = "Skladem" }).ClickAsync();

        var filters = page.GetByRole(AriaRole.Group, new() { Name = "Aktivní filtry" });
        await Expect(filters.GetByText("Stav: Skladem")).ToBeVisibleAsync();
        await Expect(funnel).ToHaveAttributeAsync("aria-label", "Filtrovat podle stavu (filtr je aktivní)");
        await Expect(GetTotalCount(page, 16)).ToBeVisibleAsync();
        await Expect(GetBodyRows(page)).ToHaveCountAsync(10);

        // The row of active filters must still fit on the screen.
        await AssertPageFitsScreenAsync(page);

        await filters.GetByRole(AriaRole.Button, new() { Name = "Zrušit filtry" }).ClickAsync();
        await Expect(filters).ToBeHiddenAsync();
        await Expect(GetTotalCount(page, 37)).ToBeVisibleAsync();
    }

    private static async Task ChangePagesAsync(IPage page)
    {
        var paging = page.GetByRole(AriaRole.Navigation, new() { Name = "Stránkování" });
        var first = paging.GetByRole(AriaRole.Button, new() { Name = "První stránka" });
        var previous = paging.GetByRole(AriaRole.Button, new() { Name = "Předchozí stránka" });
        var next = paging.GetByRole(AriaRole.Button, new() { Name = "Další stránka" });
        var last = paging.GetByRole(AriaRole.Button, new() { Name = "Poslední stránka" });
        var current = paging.GetByRole(AriaRole.Button, new() { Name = "přejít na stránku" });

        await Expect(current).ToHaveTextAsync("1 / 4");
        await Expect(first).ToBeDisabledAsync();
        await Expect(previous).ToBeDisabledAsync();

        await last.ClickAsync();
        await Expect(current).ToHaveTextAsync("4 / 4");
        await Expect(GetBodyRows(page)).ToHaveCountAsync(7);
        await Expect(next).ToBeDisabledAsync();
        await Expect(last).ToBeDisabledAsync();

        await previous.ClickAsync();
        await Expect(current).ToHaveTextAsync("3 / 4");
        await first.ClickAsync();
        await Expect(current).ToHaveTextAsync("1 / 4");
        await next.ClickAsync();
        await Expect(current).ToHaveTextAsync("2 / 4");

        // Jumping to a page: a number out of range is refused, Enter confirms a valid one.
        await current.ClickAsync();
        var pageInput = paging.GetByRole(AriaRole.Spinbutton, new() { Name = "Číslo stránky" });
        await Expect(pageInput).ToBeFocusedAsync();
        await pageInput.FillAsync("5");
        await pageInput.PressAsync("Enter");
        await Expect(pageInput).ToHaveAttributeAsync("aria-invalid", "true");
        await pageInput.FillAsync("4");
        await pageInput.PressAsync("Enter");
        await Expect(current).ToHaveTextAsync("4 / 4");

        await first.ClickAsync();
        await Expect(current).ToHaveTextAsync("1 / 4");
    }

    // „Zrušit“ of assigned equipment looks disabled, but a click on it explains why it is not possible.
    private static async Task TryDeleteAssignedAsync(IPage page)
    {
        var menu = await OpenRowMenuAsync(page, AssignedInventoryNumber);
        var deleteItem = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Zrušit" });
        await Expect(deleteItem).ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(deleteItem).ToHaveAttributeAsync("title", ErrorMessages.CannotDeleteAssigned);

        // Playwright refuses to click an aria-disabled element; a user's click reaches it.
        await deleteItem.ClickAsync(new() { Force = true });

        var info = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Akci nelze provést" });
        await Expect(info).ToContainTextAsync(ErrorMessages.CannotDeleteAssigned);
        await info.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Expect(info).ToBeHiddenAsync();
        await Expect(GetTotalCount(page, 37)).ToBeVisibleAsync();
    }

    // Enter on a focused row opens it; the popup with both assignment fields fits without scrolling.
    private static async Task OpenAssignedRecordAsync(IPage page)
    {
        var row = GetRow(page, AssignedInventoryNumber);
        await row.FocusAsync();
        await row.PressAsync("Enter");

        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Upravit záznam" });
        await Expect(GetInput(dialog, "Inventární číslo")).ToBeFocusedAsync();
        await Expect(GetInput(dialog, "Přiděleno komu")).ToBeVisibleAsync();
        await Expect(GetInput(dialog, "Datum přidělení")).ToBeVisibleAsync();

        var modalBody = dialog.Locator(".modal-body");
        var bodyFits = await modalBody.EvaluateAsync<bool>("body => body.scrollHeight <= body.clientHeight");
        Assert.True(bodyFits, "The popup body has a scrollbar.");
        var dialogBox = await dialog.Locator(".modal-content").BoundingBoxAsync();
        Assert.NotNull(dialogBox);
        Assert.True(dialogBox.Y + dialogBox.Height <= FullHdViewportHeight, "The popup does not fit on the screen.");

        // Nothing was changed, so the popup closes without asking.
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Storno" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
    }

    private static async Task CreateWithValidationErrorThenFixAsync(IPage page)
    {
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Nový záznam" });
        var inventoryNumber = GetInput(dialog, "Inventární číslo");

        // The suggested inventory number is not an unsaved change: the popup closes without asking.
        await page.GetByRole(AriaRole.Button, new() { Name = "Nový záznam" }).ClickAsync();
        await Expect(inventoryNumber).ToBeFocusedAsync();
        await Expect(inventoryNumber).ToHaveValueAsync(InventoryNumber);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Storno" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Nový záznam" }).ClickAsync();
        await Expect(inventoryNumber).ToBeFocusedAsync();
        await Expect(inventoryNumber).ToHaveValueAsync(InventoryNumber);

        await inventoryNumber.FillAsync(AssignedInventoryNumber);
        await GetInput(dialog, "Název").FillAsync(Name);
        await GetInput(dialog, "Kategorie").SelectOptionAsync(new SelectOptionValue { Label = "Monitor" });
        await GetInput(dialog, "Datum pořízení").FillAsync("2026-01-15");
        await GetInput(dialog, "Pořizovací cena (Kč)").FillAsync("4990.50");
        await ClickSaveAsync(dialog);

        // The duplicate is found by the server; its error is shown at the field and the popup stays open.
        await Expect(GetValidationMessage(inventoryNumber)).ToHaveTextAsync(ErrorMessages.InventoryNumberDuplicate);
        await Expect(inventoryNumber).ToHaveAttributeAsync("aria-invalid", "true");

        // Typing hides the error at once, so „Uložit“ does not move away under the mouse when it is clicked.
        await inventoryNumber.FillAsync(InventoryNumber);
        await Expect(GetValidationMessage(inventoryNumber)).ToHaveCountAsync(0);
        await ClickSaveAsync(dialog);

        await Expect(dialog).ToBeHiddenAsync();
        var toast = page.GetByRole(AriaRole.Status).Filter(new() { HasText = "Záznam byl uložen." });
        await Expect(toast).ToBeVisibleAsync();
        await Expect(GetTotalCount(page, 38)).ToBeVisibleAsync();

        await toast.GetByRole(AriaRole.Button, new() { Name = "Zavřít oznámení" }).ClickAsync();
        await Expect(page.GetByText("Záznam byl uložen.")).ToBeHiddenAsync();
    }

    private static async Task SearchAsync(IPage page)
    {
        await page.GetByLabel("Hledat", new() { Exact = true }).FillAsync(InventoryNumber);

        await Expect(GetBodyRows(page)).ToHaveCountAsync(1);
        await Expect(GetRow(page)).ToContainTextAsync(Name);
        await Expect(GetTotalCount(page, 1)).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Group, new() { Name = "Aktivní filtry" }))
            .ToContainTextAsync($"Hledání: „{InventoryNumber}“");
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Export CSV" })).ToHaveAttributeAsync(
            "href", $"api/equipment/export?search={InventoryNumber}&sortDir=Ascending");
    }

    // A click on the row opens the record.
    private static async Task EditAsync(IPage page)
    {
        await GetRow(page).GetByRole(AriaRole.Cell, new() { Name = Name }).ClickAsync();
        var dialog = await WaitForEditDialogAsync(page);
        var name = GetInput(dialog, "Název");
        await Expect(name).ToHaveValueAsync(Name);

        await name.FillAsync(EditedName);
        await ClickSaveAsync(dialog);

        await Expect(dialog).ToBeHiddenAsync();
        await Expect(GetRow(page)).ToContainTextAsync(EditedName);
    }

    private static async Task CloseWithUnsavedChangesAsync(IPage page)
    {
        var menu = await OpenRowMenuAsync(page, InventoryNumber);
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Upravit" }).ClickAsync();
        var dialog = await WaitForEditDialogAsync(page);
        var name = GetInput(dialog, "Název");
        await Expect(name).ToHaveValueAsync(EditedName);
        await name.FillAsync(UnsavedName);

        // Neither the mouse nor Tab may reach the page under the popup, so no background action
        // (e.g. opening another record) can replace the unsaved form.
        var pageContent = page.Locator(".equipment-page-content");
        await Expect(pageContent).ToHaveAttributeAsync("inert", AnyValue);

        await dialog.GetByRole(AriaRole.Button, new() { Name = "Storno" }).ClickAsync();
        var confirm = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Neuložené změny" });
        await Expect(confirm).ToBeVisibleAsync();

        // The same for the form under the close confirmation. Located by CSS: an inert element is not in the accessibility tree.
        var popup = page.Locator("[aria-labelledby='equipment-modal-title']");
        await Expect(popup).ToHaveAttributeAsync("inert", AnyValue);

        // Going back keeps the popup with the unsaved value.
        await confirm.GetByRole(AriaRole.Button, new() { Name = "Pokračovat v úpravách" }).ClickAsync();
        await Expect(confirm).ToBeHiddenAsync();
        await Expect(popup).Not.ToHaveAttributeAsync("inert", AnyValue);
        await Expect(name).ToHaveValueAsync(UnsavedName);

        await dialog.GetByRole(AriaRole.Button, new() { Name = "Storno" }).ClickAsync();
        await confirm.GetByRole(AriaRole.Button, new() { Name = "Zavřít bez uložení" }).ClickAsync();

        await Expect(dialog).ToBeHiddenAsync();
        await Expect(pageContent).Not.ToHaveAttributeAsync("inert", AnyValue);
        await Expect(GetRow(page)).ToContainTextAsync(EditedName);
    }

    private static async Task DeleteAsync(IPage page)
    {
        var menu = await OpenRowMenuAsync(page, InventoryNumber);
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Zrušit" }).ClickAsync();
        var confirm = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Zrušit záznam" });
        await Expect(confirm).ToContainTextAsync($"Opravdu zrušit záznam {InventoryNumber}");

        await confirm.GetByRole(AriaRole.Button, new() { Name = "Zrušit záznam", Exact = true }).ClickAsync();

        await Expect(confirm).ToBeHiddenAsync();
        await Expect(page.GetByRole(AriaRole.Status).Filter(new() { HasText = "Záznam byl zrušen." })).ToBeVisibleAsync();
        await Expect(GetRow(page)).ToHaveCountAsync(0);
        await Expect(page.GetByText("Žádné záznamy neodpovídají filtru.")).ToBeVisibleAsync();
    }

    private static async Task ShowDeletedAsync(IPage page)
    {
        await page.GetByLabel("Zobrazit zrušené").CheckAsync();

        var row = GetRow(page);
        await Expect(row).ToBeVisibleAsync();
        await Expect(GetInventoryNumberCell(row)).ToHaveCSSAsync("text-decoration-line", "line-through");

        var menu = await OpenRowMenuAsync(page, InventoryNumber);
        await Expect(menu.GetByRole(AriaRole.Menuitem)).ToHaveTextAsync(new[] { "Detail", "Obnovit" });
    }

    private static async Task RestoreAsync(IPage page)
    {
        var menu = page.GetByRole(AriaRole.Menu, new() { Name = $"Akce záznamu {InventoryNumber}" });
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Obnovit" }).ClickAsync();

        await Expect(page.GetByRole(AriaRole.Status).Filter(new() { HasText = "Záznam byl obnoven." })).ToBeVisibleAsync();
        var row = GetRow(page);
        await Expect(GetInventoryNumberCell(row)).ToHaveCSSAsync("text-decoration-line", "none");

        menu = await OpenRowMenuAsync(page, InventoryNumber);
        await Expect(menu.GetByRole(AriaRole.Menuitem)).ToHaveTextAsync(new[] { "Upravit", "Zrušit" });
    }

    private static async Task<ILocator> OpenRowMenuAsync(IPage page, string inventoryNumber)
    {
        var label = $"Akce záznamu {inventoryNumber}";
        await page.GetByRole(AriaRole.Button, new() { Name = label }).ClickAsync();
        var menu = page.GetByRole(AriaRole.Menu, new() { Name = label });
        await Expect(menu).ToBeVisibleAsync();
        return menu;
    }

    private static async Task<ILocator> WaitForEditDialogAsync(IPage page)
    {
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Upravit záznam" });

        // The popup focuses the first field once the record is loaded; typing earlier could be lost.
        await Expect(GetInput(dialog, "Inventární číslo")).ToBeFocusedAsync();
        return dialog;
    }

    private static async Task AssertPageFitsScreenAsync(IPage page)
    {
        await Expect(page.GetByRole(AriaRole.Navigation, new() { Name = "Stránkování" })).ToBeVisibleAsync();
        var fits = await page.EvaluateAsync<bool>("() => document.documentElement.scrollHeight <= window.innerHeight");
        Assert.True(fits, "The page has a vertical scrollbar.");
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

    private static ILocator GetRow(IPage page, string inventoryNumber = InventoryNumber)
    {
        var row = GetBodyRows(page).Filter(new() { HasText = inventoryNumber });
        return row;
    }

    // The first cell holds the row menu, the second the inventory number.
    private static ILocator GetInventoryNumberCell(ILocator row)
    {
        var cell = row.GetByRole(AriaRole.Cell).Nth(1);
        return cell;
    }

    private static ILocator GetTotalCount(IPage page, int count)
    {
        var totalCount = page.GetByText($"Celkem: {count}", new() { Exact = true });
        return totalCount;
    }
}
