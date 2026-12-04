using EquipmentRegistry.Client.Services;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.Client.Pages;

/// <summary>
/// Page with the equipment list. Holds the state of the filters, sorting and paging and reloads
/// the list from the API on every change.
/// </summary>
public partial class EquipmentPage(EquipmentApiClient equipmentApi, CategoryApiClient categoryApi) : IDisposable
{
    private static readonly TimeSpan SearchDebounceDelay = TimeSpan.FromMilliseconds(300);

    private readonly EquipmentQuery _query = new();
    private IReadOnlyList<CategoryDto> _categories = [];
    private PagedResult<EquipmentListItemDto>? _result;
    private bool _isLoading;
    private string? _errorMessage;
    private CancellationTokenSource? _searchDebounce;
    private CancellationTokenSource? _loadCancellation;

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

    private async Task HandleSortAsync(EquipmentSortColumn column)
    {
        if (_query.SortBy == column)
        {
            _query.SortDir = _query.SortDir == SortDirection.Ascending
                ? SortDirection.Descending
                : SortDirection.Ascending;
        }
        else
        {
            _query.SortBy = column;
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

    private void CancelPendingSearch()
    {
        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        _searchDebounce = null;
    }
}
