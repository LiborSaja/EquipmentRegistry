using EquipmentRegistry.Client.Components;
using EquipmentRegistry.Client.Models;
using EquipmentRegistry.Client.Services;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Validation;

namespace EquipmentRegistry.Client.Pages;

/// <summary>
/// Page with the equipment list. Holds the state of the filters, sorting and paging and reloads
/// the list from the API on every change. Opens the popup for creating and editing records,
/// cancels (soft deletes) and restores records from the table and reports the results.
/// </summary>
public partial class EquipmentPage(EquipmentApiClient equipmentApi, CategoryApiClient categoryApi) : IDisposable
{
    private const string SavedMessage = "Záznam byl uložen.";
    private const string DeletedMessage = "Záznam byl zrušen.";
    private const string RestoredMessage = "Záznam byl obnoven.";

    private static readonly TimeSpan SearchDebounceDelay = TimeSpan.FromMilliseconds(300);

    private readonly EquipmentQuery _query = new();
    private IReadOnlyList<CategoryDto> _categories = [];
    private PagedResult<EquipmentListItemDto>? _result;
    private bool _isLoading;
    private string? _errorMessage;
    private CancellationTokenSource? _searchDebounce;
    private CancellationTokenSource? _loadCancellation;
    private EquipmentListItemDto? _itemToDelete;
    private string? _infoMessage;
    private bool _isActionRunning;
    private bool _isModalOpen;

    // Assigned by @ref when the page renders for the first time, before the user can click anything.
    private EquipmentModal _equipmentModal = null!;
    private Toast _toast = null!;

    private bool HasActiveFilter
    {
        get
        {
            var hasActiveFilter = !string.IsNullOrWhiteSpace(_query.Search)
                || _query.CategoryId is not null
                || _query.Status is not null;
            return hasActiveFilter;
        }
    }

    private bool IsBackgroundInert
    {
        get
        {
            var isBackgroundInert = _isModalOpen || _itemToDelete is not null || _infoMessage is not null;
            return isBackgroundInert;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CancelPendingSearch();
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
    }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        await LoadCategoriesAndEquipmentAsync();
    }

    private async Task RetryAsync()
    {
        await LoadCategoriesAndEquipmentAsync();
    }

    // The categories are needed by the filter (and later by the popup), so the page loads them first
    // and shows an error with a retry when they cannot be loaded.
    private async Task LoadCategoriesAndEquipmentAsync()
    {
        _errorMessage = null;
        if (_categories.Count == 0)
        {
            var categoriesResult = await categoryApi.GetAllAsync();
            if (!categoriesResult.IsSuccess)
            {
                _errorMessage = categoriesResult.ErrorMessage;
                return;
            }

            _categories = categoriesResult.Value;
        }

        await LoadEquipmentAsync();
    }

    private async Task HandleSearchChangedAsync(string? search)
    {
        _query.Search = search;

        // Every keystroke cancels the previous wait, so the list is reloaded only after the user stops typing.
        CancelPendingSearch();
        _searchDebounce = new CancellationTokenSource();
        try
        {
            await Task.Delay(SearchDebounceDelay, _searchDebounce.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        _query.Page = 1;
        await LoadEquipmentAsync();
    }

    private async Task HandleCategoryChangedAsync(Guid? categoryId)
    {
        _query.CategoryId = categoryId;
        await ReloadFromFirstPageAsync();
    }

    private async Task HandleStatusChangedAsync(EquipmentStatus? status)
    {
        _query.Status = status;
        await ReloadFromFirstPageAsync();
    }

    private async Task HandleIncludeDeletedChangedAsync(bool includeDeleted)
    {
        _query.IncludeDeleted = includeDeleted;
        await ReloadFromFirstPageAsync();
    }

    private async Task RemoveSearchAsync()
    {
        _query.Search = null;
        await ReloadFromFirstPageAsync();
    }

    // „Zobrazit zrušené“ is not a filter of the list but a view option, so it stays as it is.
    private async Task ClearFiltersAsync()
    {
        _query.Search = null;
        _query.CategoryId = null;
        _query.Status = null;
        await ReloadFromFirstPageAsync();
    }

    // Each click on a column moves it to the next state: none → ascending → descending → none.
    private async Task HandleSortAsync(EquipmentSortColumn column)
    {
        // Without a chosen column (null) the server sorts by inventory number ascending. With inventory numbers
        // assigned one after another this is effectively the order of creation, and unlike the order of the
        // records in the data file it stays valid when the data move to a database.
        if (_query.SortBy != column)
        {
            _query.SortBy = column;
            _query.SortDir = SortDirection.Ascending;
        }
        else if (_query.SortDir == SortDirection.Ascending)
        {
            _query.SortDir = SortDirection.Descending;
        }
        else
        {
            _query.SortBy = null;
            _query.SortDir = SortDirection.Ascending;
        }

        await ReloadFromFirstPageAsync();
    }

    private async Task HandlePageChangedAsync(int page)
    {
        _query.Page = page;
        await LoadEquipmentAsync();
    }

    // The search text is already part of the query, so a pending debounced search would only repeat this load.
    private async Task ReloadFromFirstPageAsync()
    {
        CancelPendingSearch();
        _query.Page = 1;
        await LoadEquipmentAsync();
    }

    private async Task LoadEquipmentAsync()
    {
        // Cancelling the previous request guarantees that an older response never overwrites a newer one.
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
        _loadCancellation = new CancellationTokenSource();
        var token = _loadCancellation.Token;

        _isLoading = true;
        _errorMessage = null;
        StateHasChanged();

        try
        {
            var result = await equipmentApi.GetListAsync(_query, token);
            if (result.IsSuccess && result.Value.Items.Count == 0 && _query.Page > 1)
            {
                // The page is empty after its last record was cancelled (or the data changed), so the last
                // existing page is shown instead of an empty table.
                _query.Page = Math.Max(1, result.Value.TotalPages);
                await LoadEquipmentAsync();
                return;
            }

            if (result.IsSuccess)
            {
                _result = result.Value;
            }
            else
            {
                _errorMessage = result.ErrorMessage;
            }

            _isLoading = false;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // A newer request has replaced this one and owns the loading state.
        }
    }

    // Paging is not part of the URL, so the export contains all pages of the current filter.
    private string GetExportUrl()
    {
        var url = equipmentApi.GetExportUrl(_query);
        return url;
    }

    private string GetCategoryName(Guid categoryId)
    {
        var name = _categories.FirstOrDefault(category => category.Id == categoryId)?.Name ?? string.Empty;
        return name;
    }

    private async Task OpenCreateModalAsync()
    {
        _isModalOpen = true;
        await _equipmentModal.ShowCreateAsync();
    }

    private async Task OpenRecordAsync(EquipmentListItemDto item)
    {
        _isModalOpen = true;
        await _equipmentModal.ShowEditAsync(item.Id);
    }

    private void HandleModalClosed()
    {
        _isModalOpen = false;
    }

    private async Task HandleSavedAsync()
    {
        _toast.Show(SavedMessage);
        await LoadEquipmentAsync();
    }

    // When the record cannot be cancelled (e.g. assigned equipment), the user learns why right away instead
    // of confirming first. The server checks the rule again, e.g. when someone else has just assigned the equipment.
    private void RequestDelete(EquipmentListItemDto item)
    {
        var blocker = EquipmentStateRules.GetDeleteBlocker(item.Status, item.IsDeleted);
        if (blocker is not null)
        {
            _infoMessage = blocker;
            return;
        }

        _itemToDelete = item;
    }

    private void CancelDelete()
    {
        _itemToDelete = null;
    }

    private string GetDeleteQuestion()
    {
        if (_itemToDelete is null)
        {
            return string.Empty;
        }

        var question = $"Opravdu zrušit záznam {_itemToDelete.InventoryNumber} – {_itemToDelete.Name}?";
        return question;
    }

    // The version from the list is sent, so a record changed by someone else in the meantime is not cancelled.
    private async Task DeleteConfirmedAsync()
    {
        var item = _itemToDelete;
        _itemToDelete = null;
        if (item is null || _isActionRunning)
        {
            return;
        }

        _isActionRunning = true;
        var result = await equipmentApi.DeleteAsync(item.Id, item.Version);
        await FinishActionAsync(result, DeletedMessage);
    }

    private async Task RestoreAsync(EquipmentListItemDto item)
    {
        if (_isActionRunning)
        {
            return;
        }

        _isActionRunning = true;
        var result = await equipmentApi.RestoreAsync(item.Id, item.Version);
        await FinishActionAsync(result, RestoredMessage);
    }

    // The list is reloaded after a failed action too: a failure such as a version conflict means
    // the shown data are outdated.
    private async Task FinishActionAsync(ApiResult<EquipmentDetailDto> result, string successMessage)
    {
        if (result.IsSuccess)
        {
            _toast.Show(successMessage);
        }
        else
        {
            _infoMessage = result.ErrorMessage;
        }

        _isActionRunning = false;
        await LoadEquipmentAsync();
    }

    private void CloseInfo()
    {
        _infoMessage = null;
    }

    private void CancelPendingSearch()
    {
        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        _searchDebounce = null;
    }
}
