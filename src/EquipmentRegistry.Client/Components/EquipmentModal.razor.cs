using System.Globalization;
using System.Net;
using EquipmentRegistry.Client.Models;
using EquipmentRegistry.Client.Services;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Validation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace EquipmentRegistry.Client.Components;

/// <summary>
/// Popup for creating a record, editing an active record and viewing a cancelled record (read-only).
/// Checks the form with the shared field rules, shows the server's field errors at the same fields
/// and offers to reload the record after a version conflict.
/// </summary>
public partial class EquipmentModal(EquipmentApiClient equipmentApi)
{
    // Client and server errors are keyed by the camelCase API field name; this maps them to the form
    // properties, so both appear at the same input. Errors of other fields (e.g. version) go to the alert.
    private static readonly Dictionary<string, string> FormPropertiesByApiField = new()
    {
        [FieldNames.InventoryNumber] = nameof(EquipmentFormModel.InventoryNumber),
        [FieldNames.Name] = nameof(EquipmentFormModel.Name),
        [FieldNames.CategoryId] = nameof(EquipmentFormModel.CategoryId),
        [FieldNames.Status] = nameof(EquipmentFormModel.Status),
        [FieldNames.AssignedTo] = nameof(EquipmentFormModel.AssignedTo),
        [FieldNames.AssignedDate] = nameof(EquipmentFormModel.AssignedDate),
        [FieldNames.PurchaseDate] = nameof(EquipmentFormModel.PurchaseDate),
        [FieldNames.PurchasePrice] = nameof(EquipmentFormModel.PurchasePrice),
        [FieldNames.WarrantyUntil] = nameof(EquipmentFormModel.WarrantyUntil),
        [FieldNames.Note] = nameof(EquipmentFormModel.Note)
    };

    private readonly List<string> _errorDetails = [];
    private bool _isVisible;
    private bool _isLoading;
    private bool _isSaving;
    private bool _isCloseConfirmVisible;
    private bool _shouldFocusFirstField;
    private Guid? _recordId;
    private EquipmentDetailDto? _record;
    private EquipmentFormModel _model = EquipmentFormModel.CreateEmpty(null);
    private EditContext? _editContext;
    private ValidationMessageStore? _messageStore;
    private InputText? _inventoryNumberInput;
    private string? _loadErrorMessage;
    private string? _errorMessage;
    private bool _canReload;
    private bool _isRecordMissing;

    /// <summary>
    /// Categories offered in the category select.
    /// </summary>
    [Parameter]
    public IReadOnlyList<CategoryDto> Categories { get; set; } = [];

    /// <summary>
    /// Raised after a record was created or updated and the popup closed; the parent reloads the list.
    /// </summary>
    [Parameter]
    public EventCallback OnSaved { get; set; }

    private bool IsReadOnly
    {
        get
        {
            var isReadOnly = _record is not null && _record.IsDeleted;
            return isReadOnly;
        }
    }

    /// <summary>
    /// Opens the popup with an empty form for a new record, with the suggested inventory number filled in.
    /// </summary>
    /// <returns>A task completed when the form is shown.</returns>
    public async Task ShowCreateAsync()
    {
        ResetState();
        _recordId = null;
        _isVisible = true;
        _isLoading = true;
        StateHasChanged();

        // The suggestion is only a convenience: when it cannot be loaded (or no number is left),
        // the field stays empty and the user types the number.
        var result = await equipmentApi.GetNextInventoryNumberAsync();

        // The user may have closed the popup (and opened a record) while the suggestion was loading.
        if (!_isVisible || _recordId is not null)
        {
            return;
        }

        _isLoading = false;
        var suggestedNumber = result.IsSuccess ? result.Value.InventoryNumber : null;
        SetModel(EquipmentFormModel.CreateEmpty(suggestedNumber));
        StateHasChanged();
    }

    /// <summary>
    /// Opens the popup and loads the record from the API, so the form has the current values and version.
    /// An active record is editable right away, a cancelled one is read-only.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <returns>A task completed when the record is loaded.</returns>
    public async Task ShowEditAsync(Guid id)
    {
        ResetState();
        _recordId = id;
        _isVisible = true;
        await LoadRecordAsync(id);
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_shouldFocusFirstField && _inventoryNumberInput?.Element is not null)
        {
            _shouldFocusFirstField = false;
            await _inventoryNumberInput.Element.Value.FocusAsync();
        }
    }

    private string GetTitle()
    {
        string title;
        if (_recordId is null)
        {
            title = "Nový záznam";
        }
        else if (IsReadOnly)
        {
            title = "Zrušený záznam";
        }
        else
        {
            title = "Upravit záznam";
        }

        return title;
    }

    private string GetDeletedAtText()
    {
        if (_record?.DeletedAt is null)
        {
            return string.Empty;
        }

        // The time is stored in UTC, the user expects it in the time zone of the browser. The format is
        // fully fixed, so the invariant culture gives the Czech format without needing cs-CZ data in the browser.
        var localTime = _record.DeletedAt.Value.ToLocalTime();
        var text = localTime.ToString(DisplayFormats.DateAndTime, CultureInfo.InvariantCulture);
        return text;
    }

    private async Task LoadRecordAsync(Guid id)
    {
        _isLoading = true;
        StateHasChanged();

        var result = await equipmentApi.GetByIdAsync(id);

        // The user may have closed the popup (and opened another record) while the record was loading.
        if (!_isVisible || _recordId != id)
        {
            return;
        }

        _isLoading = false;
        if (result.IsSuccess)
        {
            _record = result.Value;
            SetModel(EquipmentFormModel.FromDetail(result.Value));
        }
        else
        {
            _loadErrorMessage = result.ErrorMessage;
        }

        StateHasChanged();
    }

    // Reloading after a version conflict replaces the user's changes with the current data, so the form
    // starts again without unsaved changes.
    private async Task ReloadAsync()
    {
        if (_recordId is null)
        {
            return;
        }

        var id = _recordId.Value;
        ResetState();
        await LoadRecordAsync(id);
    }

    private void SetModel(EquipmentFormModel model)
    {
        _model = model;
        _editContext = new EditContext(model);
        _editContext.OnValidationRequested += HandleValidationRequested;
        _editContext.OnFieldChanged += HandleFieldChanged;
        _messageStore = new ValidationMessageStore(_editContext);
        _shouldFocusFirstField = !IsReadOnly;
    }

    private void ResetState()
    {
        _isLoading = false;
        _isSaving = false;
        _isCloseConfirmVisible = false;
        _record = null;
        _editContext = null;
        _messageStore = null;
        _loadErrorMessage = null;
        ClearErrors();
    }

    private void ClearErrors()
    {
        _messageStore?.Clear();
        _errorMessage = null;
        _errorDetails.Clear();
        _canReload = false;
        _isRecordMissing = false;
    }

    // Runs on submit before OnValidSubmit: the form is sent only when no field has an error.
    private void HandleValidationRequested(object? sender, ValidationRequestedEventArgs args)
    {
        ClearErrors();

        // "Today" is the date of the user's computer; the server checks again in the company time zone.
        var today = DateOnly.FromDateTime(DateTime.Now);
        var fieldErrors = EquipmentFieldRules.Validate(_model.ToRequest(), today);
        foreach (var (field, messages) in fieldErrors)
        {
            foreach (var message in messages)
            {
                AddError(field, message);
            }
        }
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        // The user is fixing the field, so its error is hidden until the next save attempt.
        _messageStore?.Clear(args.FieldIdentifier);
        _editContext?.NotifyValidationStateChanged();

        // The assignment fields are shown only for the Assigned status, so a changed status must re-render the form.
        StateHasChanged();
    }

    // Text fields hide their error already while the user types. Hiding it only on change, when the field loses
    // the focus, would move the buttons under the mouse pointer when the user clicks „Uložit“ right after fixing
    // the value, and the click would be lost.
    private void ClearFieldError(string propertyName)
    {
        if (_editContext is null)
        {
            return;
        }

        _messageStore?.Clear(_editContext.Field(propertyName));
        _editContext.NotifyValidationStateChanged();
    }

    private void AddError(string apiField, string message)
    {
        if (_editContext is not null && FormPropertiesByApiField.TryGetValue(apiField, out var propertyName))
        {
            _messageStore?.Add(_editContext.Field(propertyName), message);
            return;
        }

        _errorDetails.Add(message);
    }

    private async Task SaveAsync()
    {
        _isSaving = true;

        var request = _model.ToRequest();
        var result = _recordId is null
            ? await equipmentApi.CreateAsync(request)
            : await equipmentApi.UpdateAsync(_recordId.Value, request);

        _isSaving = false;
        if (result.IsSuccess)
        {
            // The popup closes right away, not only after the parent has reloaded the list.
            _isVisible = false;
            StateHasChanged();
            await OnSaved.InvokeAsync();
            return;
        }

        ShowSaveError(result);
    }

    private void ShowSaveError(ApiResult<EquipmentDetailDto> result)
    {
        _errorMessage = result.ErrorMessage;
        _canReload = result.StatusCode == HttpStatusCode.Conflict && _recordId is not null;
        _isRecordMissing = result.StatusCode == HttpStatusCode.NotFound;

        foreach (var (field, messages) in result.FieldErrors)
        {
            foreach (var message in messages)
            {
                AddError(field, message);
            }
        }

        _editContext?.NotifyValidationStateChanged();
    }

    private void RequestClose()
    {
        // A missing record cannot be saved any more, so there is nothing to confirm.
        var hasUnsavedChanges = _editContext is not null && !IsReadOnly && !_isRecordMissing && _model.IsDirty();
        if (hasUnsavedChanges)
        {
            _isCloseConfirmVisible = true;
            return;
        }

        Close();
    }

    private void CancelClose()
    {
        _isCloseConfirmVisible = false;
    }

    private void Close()
    {
        _isVisible = false;
        _isCloseConfirmVisible = false;
    }
}
