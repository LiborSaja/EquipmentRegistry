using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Results;
using EquipmentRegistry.Common.Validation;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.Business.Validation;

/// <summary>
/// Server-side validation of an equipment request: the field rules shared with the client plus the rules
/// that need stored data. The uniqueness of the inventory number is checked by the repository during
/// the write, under the same lock, so it cannot be bypassed by two concurrent requests.
/// </summary>
public class EquipmentValidator(ICategoryRepository categoryRepository, BusinessClock clock)
{
    /// <summary>
    /// Checks the field rules (with "today" in the company time zone) and that the category exists.
    /// </summary>
    /// <param name="request">The values to check.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The normalized values with all required values present, or a validation error with errors per field.</returns>
    public async Task<OperationResult<ValidEquipmentValues>> ValidateAsync(SaveEquipmentRequest request, CancellationToken ct)
    {
        var normalized = request.Normalized();
        var fieldErrors = EquipmentFieldRules.Validate(normalized, clock.GetToday());

        // A missing category is already reported by the field rules.
        if (!fieldErrors.ContainsKey(FieldNames.CategoryId) && normalized.CategoryId is Guid categoryId)
        {
            var categoryExists = await categoryRepository.ExistsAsync(categoryId, ct);
            if (!categoryExists)
            {
                fieldErrors.AddError(FieldNames.CategoryId, ErrorMessages.CategoryNotFound);
            }
        }

        if (fieldErrors.Count > 0)
        {
            return OperationResult<ValidEquipmentValues>.Failure(OperationError.Validation(fieldErrors));
        }

        var values = ToValidValues(normalized);
        var result = OperationResult<ValidEquipmentValues>.Success(values);
        return result;
    }

    // The field rules passed, so every required value is present; the pattern only proves it to the compiler.
    private static ValidEquipmentValues ToValidValues(SaveEquipmentRequest normalized)
    {
        if (normalized is not
            {
                InventoryNumber: { } inventoryNumber,
                Name: { } name,
                CategoryId: { } categoryId,
                Status: { } status,
                PurchaseDate: { } purchaseDate,
                PurchasePrice: { } purchasePrice
            })
        {
            throw new InvalidOperationException("A request that passed the field rules is missing a required value.");
        }

        var values = new ValidEquipmentValues
        {
            InventoryNumber = inventoryNumber,
            Name = name,
            CategoryId = categoryId,
            Status = status,
            AssignedTo = normalized.AssignedTo,
            AssignedDate = normalized.AssignedDate,
            PurchaseDate = purchaseDate,
            PurchasePrice = purchasePrice,
            WarrantyUntil = normalized.WarrantyUntil,
            Note = normalized.Note
        };
        return values;
    }
}
