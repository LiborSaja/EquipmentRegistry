using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.Common.Validation;

/// <summary>
/// Pure field rules of an equipment record, used by the client for immediate feedback and by the server.
/// Rules that need stored data (unique inventory number, existing category) are checked on the server only.
/// The request is checked in its normalized form (<see cref="SaveEquipmentRequest.Normalized"/>), because it is stored so.
/// </summary>
public static class EquipmentFieldRules
{
    /// <summary>
    /// Checks all field rules of the request.
    /// </summary>
    /// <param name="request">The values to check.</param>
    /// <param name="today">Today's date in the company time zone; passed in so the rules never read the clock.</param>
    /// <returns>Error messages per camelCase field name; empty when the request is valid.</returns>
    public static FieldErrors Validate(SaveEquipmentRequest request, DateOnly today)
    {
        var errors = new FieldErrors();
        var normalized = request.Normalized();

        ValidateInventoryNumber(normalized, errors);
        ValidateName(normalized, errors);
        ValidateCategory(normalized, errors);
        ValidateNote(normalized, errors);
        ValidatePurchaseDateAndWarranty(normalized, today, errors);
        ValidatePurchasePrice(normalized, errors);
        ValidateStatusAndAssignment(normalized, today, errors);

        return errors;
    }

    private static void ValidateInventoryNumber(SaveEquipmentRequest request, FieldErrors errors)
    {
        var inventoryNumber = request.InventoryNumber;

        if (string.IsNullOrEmpty(inventoryNumber))
        {
            errors.AddError(FieldNames.InventoryNumber, ErrorMessages.InventoryNumberRequired);
        }
        else if (!InventoryNumberHelper.IsValidFormat(inventoryNumber))
        {
            errors.AddError(FieldNames.InventoryNumber, ErrorMessages.InventoryNumberInvalidFormat);
        }
    }

    private static void ValidateName(SaveEquipmentRequest request, FieldErrors errors)
    {
        var name = request.Name;

        if (name is null)
        {
            errors.AddError(FieldNames.Name, ErrorMessages.NameRequired);
        }
        else if (name.Length > EquipmentLimits.NameMaxLength)
        {
            errors.AddError(FieldNames.Name, ErrorMessages.NameTooLong);
        }
    }

    private static void ValidateCategory(SaveEquipmentRequest request, FieldErrors errors)
    {
        if (request.CategoryId is null || request.CategoryId == Guid.Empty)
        {
            errors.AddError(FieldNames.CategoryId, ErrorMessages.CategoryRequired);
        }
    }

    private static void ValidateNote(SaveEquipmentRequest request, FieldErrors errors)
    {
        var note = request.Note;

        if (note is not null && note.Length > EquipmentLimits.NoteMaxLength)
        {
            errors.AddError(FieldNames.Note, ErrorMessages.NoteTooLong);
        }
    }

    private static void ValidatePurchaseDateAndWarranty(SaveEquipmentRequest request, DateOnly today, FieldErrors errors)
    {
        if (request.PurchaseDate is null)
        {
            errors.AddError(FieldNames.PurchaseDate, ErrorMessages.PurchaseDateRequired);
        }
        else if (request.PurchaseDate > today)
        {
            errors.AddError(FieldNames.PurchaseDate, ErrorMessages.PurchaseDateInFuture);
        }

        if (request.WarrantyUntil is not null && request.PurchaseDate is not null && request.WarrantyUntil < request.PurchaseDate)
        {
            errors.AddError(FieldNames.WarrantyUntil, ErrorMessages.WarrantyUntilBeforePurchaseDate);
        }
    }

    private static void ValidatePurchasePrice(SaveEquipmentRequest request, FieldErrors errors)
    {
        if (request.PurchasePrice is null)
        {
            errors.AddError(FieldNames.PurchasePrice, ErrorMessages.PurchasePriceRequired);
        }
        else if (request.PurchasePrice < 0)
        {
            errors.AddError(FieldNames.PurchasePrice, ErrorMessages.PurchasePriceNegative);
        }
        else if (!MoneyHelper.HasAtMostTwoDecimals(request.PurchasePrice.Value))
        {
            errors.AddError(FieldNames.PurchasePrice, ErrorMessages.PurchasePriceTooManyDecimals);
        }
    }

    private static void ValidateStatusAndAssignment(SaveEquipmentRequest request, DateOnly today, FieldErrors errors)
    {
        // Without a known status it is unclear whether the assignment fields may be filled in, so they are not checked.
        if (request.Status is null)
        {
            errors.AddError(FieldNames.Status, ErrorMessages.StatusRequired);
            return;
        }

        if (!Enum.IsDefined(request.Status.Value))
        {
            errors.AddError(FieldNames.Status, ErrorMessages.StatusInvalid);
            return;
        }

        var assignedTo = request.AssignedTo;

        if (request.Status != EquipmentStatus.Assigned)
        {
            // Values are reported instead of silently cleared, so the user does not lose data unknowingly.
            if (assignedTo is not null)
            {
                errors.AddError(FieldNames.AssignedTo, ErrorMessages.AssignedToMustBeEmpty);
            }

            if (request.AssignedDate is not null)
            {
                errors.AddError(FieldNames.AssignedDate, ErrorMessages.AssignedDateMustBeEmpty);
            }

            return;
        }

        if (assignedTo is null)
        {
            errors.AddError(FieldNames.AssignedTo, ErrorMessages.AssignedToRequired);
        }
        else if (assignedTo.Length > EquipmentLimits.AssignedToMaxLength)
        {
            errors.AddError(FieldNames.AssignedTo, ErrorMessages.AssignedToTooLong);
        }

        if (request.AssignedDate is null)
        {
            errors.AddError(FieldNames.AssignedDate, ErrorMessages.AssignedDateRequired);
            return;
        }

        if (request.AssignedDate > today)
        {
            errors.AddError(FieldNames.AssignedDate, ErrorMessages.AssignedDateInFuture);
        }

        if (request.PurchaseDate is not null && request.AssignedDate < request.PurchaseDate)
        {
            errors.AddError(FieldNames.AssignedDate, ErrorMessages.AssignedDateBeforePurchaseDate);
        }
    }
}
