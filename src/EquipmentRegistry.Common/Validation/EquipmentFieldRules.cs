using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Extensions;
using EquipmentRegistry.Common.Helpers;

namespace EquipmentRegistry.Common.Validation;

/// <summary>
/// Pure field rules of an equipment record, used by the client for immediate feedback and by the server.
/// Rules that need stored data (unique inventory number, existing category) are checked on the server only.
/// Text values are checked after trimming, because they are stored trimmed.
/// </summary>
public static class EquipmentFieldRules
{
    /// <summary>
    /// Checks all field rules of the request.
    /// </summary>
    /// <param name="request">The values to check.</param>
    /// <param name="today">Today's date in the company time zone; passed in so the rules never read the clock.</param>
    /// <returns>Error messages per camelCase field name; empty when the request is valid.</returns>
    public static Dictionary<string, List<string>> Validate(SaveEquipmentRequest request, DateOnly today)
    {
        var errors = new Dictionary<string, List<string>>();

        ValidateInventoryNumber(request, errors);
        ValidateName(request, errors);
        ValidateCategory(request, errors);
        ValidateNote(request, errors);
        ValidatePurchaseDateAndWarranty(request, today, errors);
        ValidatePurchasePrice(request, errors);
        ValidateStatusAndAssignment(request, today, errors);

        return errors;
    }

    private static void ValidateInventoryNumber(SaveEquipmentRequest request, Dictionary<string, List<string>> errors)
    {
        var inventoryNumber = InventoryNumberHelper.Normalize(request.InventoryNumber);

        if (inventoryNumber.Length == 0)
        {
            errors.AddError(FieldNames.InventoryNumber, ErrorMessages.InventoryNumberRequired);
        }
        else if (!InventoryNumberHelper.IsValidFormat(inventoryNumber))
        {
            errors.AddError(FieldNames.InventoryNumber, ErrorMessages.InventoryNumberInvalidFormat);
        }
    }

    private static void ValidateName(SaveEquipmentRequest request, Dictionary<string, List<string>> errors)
    {
        var name = TextNormalizer.TrimToNull(request.Name);

        if (name is null)
        {
            errors.AddError(FieldNames.Name, ErrorMessages.NameRequired);
        }
        else if (name.Length > EquipmentLimits.NameMaxLength)
        {
            errors.AddError(FieldNames.Name, ErrorMessages.NameTooLong);
        }
    }

    private static void ValidateCategory(SaveEquipmentRequest request, Dictionary<string, List<string>> errors)
    {
        if (request.CategoryId is null || request.CategoryId == Guid.Empty)
        {
            errors.AddError(FieldNames.CategoryId, ErrorMessages.CategoryRequired);
        }
    }

    private static void ValidateNote(SaveEquipmentRequest request, Dictionary<string, List<string>> errors)
    {
        var note = TextNormalizer.TrimToNull(request.Note);

        if (note is not null && note.Length > EquipmentLimits.NoteMaxLength)
        {
            errors.AddError(FieldNames.Note, ErrorMessages.NoteTooLong);
        }
    }

    private static void ValidatePurchaseDateAndWarranty(SaveEquipmentRequest request, DateOnly today, Dictionary<string, List<string>> errors)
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

    private static void ValidatePurchasePrice(SaveEquipmentRequest request, Dictionary<string, List<string>> errors)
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

    private static void ValidateStatusAndAssignment(SaveEquipmentRequest request, DateOnly today, Dictionary<string, List<string>> errors)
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

        var assignedTo = TextNormalizer.TrimToNull(request.AssignedTo);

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
