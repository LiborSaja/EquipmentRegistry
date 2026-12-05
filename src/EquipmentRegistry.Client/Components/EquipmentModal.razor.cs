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
public partial class EquipmentModal(EquipmentApiClient equipmentApi) : IDisposable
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
    private ModalPhase _phase = ModalPhase.Closed;
    private ModalMode _mode;
    private Guid? _recordId;
    private EquipmentDetailDto? _record;
    private EquipmentFormModel _model = EquipmentFormModel.CreateEmpty(null);
    private EditContext? _editContext;
    private ValidationMessageStore? _messageStore;
    private InputText? _inventoryNumberInput;
    private string? _errorMessage;
    private HttpStatusCode? _saveErrorStatus;
    private bool _isCloseConfirmVisible;
    private bool _shouldFocusFirstField;
    private CancellationTokenSource? _openCancellation;

    /// <summary>
    /// What the popup shows: a new record, an editable record or a cancelled (read-only) record.
    /// </summary>
    private enum ModalMode
    {
        Create,
        Edit,
        ReadOnly
    }

    /// <summary>
    /// Where the popup is in its lifecycle; exactly one phase applies at a time.
    /// </summary>
    private enum ModalPhase
    {
        Closed,
        Loading,
        LoadFailed,
        Ready,
        Saving
    }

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

    /// <summary>
    /// Raised whenever the popup closes (also after saving, before <see cref="OnSaved"/>), so the parent
    /// can unblock the page under the popup.
    /// </summary>
    [Parameter]
    public EventCallback OnClosed { get; set; }

    private bool IsReadOnly
    {
        get
        {
            var isReadOnly = _mode == ModalMode.ReadOnly;
            return isReadOnly;
        }
    }

    private bool IsSaving
    {
        get
        {
            var isSaving = _phase == ModalPhase.Saving;
            return isSaving;
        }
    }

    // The record was deleted by someone else, so it can no longer be saved.
    private bool IsRecordMissing
    {
        get
        {
            var isRecordMissing = _saveErrorStatus == HttpStatusCode.NotFound;
            return isRecordMissing;
        }
    }

    // After a version conflict the user can load the current data of the record.
    private bool CanReload
    {
        get
        {
            var canReload = _saveErrorStatus == HttpStatusCode.Conflict && _mode == ModalMode.Edit;
            return canReload;
        }
    }

    private bool IsFormDisabled
    {
        get
        {
            var isFormDisabled = IsReadOnly || IsRecordMissing || IsSaving;
            return isFormDisabled;
        }
    }

    /// <summary>
    /// Opens the popup with an empty form for a new record, with the suggested inventory number filled in.
    /// </summary>
    /// <returns>A task completed when the form is shown.</returns>
    public async Task ShowCreateAsync()
    {
        var openToken = Open(ModalMode.Create, recordId: null);

        // The suggestion is only a convenience: when it cannot be loaded (or no number is left),
        // the field stays empty and the user types the number.
        var result = await equipmentApi.GetNextInventoryNumberAsync();
        if (openToken.IsCancellationRequested)
        {
            return;
        }

        var suggestedNumber = result.IsSuccess ? result.Value.InventoryNumber : null;
        SetModel(EquipmentFormModel.CreateEmpty(suggestedNumber));
        _phase = ModalPhase.Ready;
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
        var openToken = Open(ModalMode.Edit, id);

        var result = await equipmentApi.GetByIdAsync(id);
        if (openToken.IsCancellationRequested)
        {
            return;
        }

        if (result.IsSuccess)
        {
            _record = result.Value;
            _mode = result.Value.IsDeleted ? ModalMode.ReadOnly : ModalMode.Edit;
            SetModel(EquipmentFormModel.FromDetail(result.Value));
            _phase = ModalPhase.Ready;
        }
        else
        {
            _errorMessage = result.ErrorMessage;
            _phase = ModalPhase.LoadFailed;
        }

        StateHasChanged();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CancelOpening();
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
        var title = _mode switch
        {
            ModalMode.Create => "Nový záznam",
            ModalMode.ReadOnly => "Zrušený záznam",
            _ => "Upravit záznam"
        };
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

    // Starts showing the popup from scratch. The returned token is cancelled when the popup is closed or opened
    // again, so a response that arrives later (e.g. for a previously opened record) is ignored.
    private CancellationToken Open(ModalMode mode, Guid? recordId)
    {
        CancelOpening();
        _openCancellation = new CancellationTokenSource();

        _mode = mode;
        _recordId = recordId;
        _record = null;
        _editContext = null;
        _messageStore = null;
        _isCloseConfirmVisible = false;
        ClearErrors();
        _phase = ModalPhase.Loading;
        StateHasChanged();

        var openToken = _openCancellation.Token;
        return openToken;
    }

    private void CancelOpening()
    {
        _openCancellation?.Cancel();
        _openCancellation?.Dispose();
        _openCancellation = null;
    }

    // Reloading after a version conflict replaces the user's changes with the current data, so the form
    // starts again without unsaved changes.
    private async Task ReloadAsync()
    {
        if (_recordId is Guid id)
        {
            await ShowEditAsync(id);
        }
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

    private void ClearErrors()
    {
        _messageStore?.Clear();
        _errorMessage = null;
        _errorDetails.Clear();
        _saveErrorStatus = null;
    }

    // Runs on submit before OnValidSubmit: the form is sent only when no field has an error.
    private void HandleValidationRequested(object? sender, ValidationRequestedEventArgs args)
    {
        ClearErrors();

        // "Today" is the date of the user's computer; the server checks again in the company time zone.
        var today = DateOnly.FromDateTime(DateTime.Now);
        var fieldErrors = EquipmentFieldRules.Validate(_model.ToRequest(), today);
        AddErrors(fieldErrors);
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

    // Errors of form fields are shown at the field, the others (e.g. version) in the alert.
    private void AddErrors(FieldErrors fieldErrors)
    {
        foreach (var (apiField, messages) in fieldErrors)
        {
            if (_editContext is not null && FormPropertiesByApiField.TryGetValue(apiField, out var propertyName))
            {
                _messageStore?.Add(_editContext.Field(propertyName), messages);
            }
            else
            {
                _errorDetails.AddRange(messages);
            }
        }
    }

    private async Task SaveAsync()
    {
        _phase = ModalPhase.Saving;

        var request = _model.ToRequest();
        var result = _recordId is Guid id
            ? await equipmentApi.UpdateAsync(id, request)
            : await equipmentApi.CreateAsync(request);

        if (result.IsSuccess)
        {
            // The popup closes right away, not only after the parent has reloaded the list.
            await CloseAsync();
            await OnSaved.InvokeAsync();
            return;
        }

        _phase = ModalPhase.Ready;
        ShowSaveError(result);
    }

    private void ShowSaveError(ApiResult<EquipmentDetailDto> result)
    {
        _errorMessage = result.ErrorMessage;
        _saveErrorStatus = result.StatusCode;

        AddErrors(result.FieldErrors);
        _editContext?.NotifyValidationStateChanged();
    }

    private async Task RequestCloseAsync()
    {
        // A missing record cannot be saved any more, so there is nothing to confirm.
        var hasUnsavedChanges = _phase == ModalPhase.Ready && !IsReadOnly && !IsRecordMissing && _model.IsDirty();
        if (hasUnsavedChanges)
        {
            _isCloseConfirmVisible = true;
            return;
        }

        await CloseAsync();
    }

    private void CancelClose()
    {
        _isCloseConfirmVisible = false;
    }

    private async Task CloseAsync()
    {
        CancelOpening();
        _phase = ModalPhase.Closed;
        _isCloseConfirmVisible = false;
        StateHasChanged();

        await OnClosed.InvokeAsync();
    }
}
