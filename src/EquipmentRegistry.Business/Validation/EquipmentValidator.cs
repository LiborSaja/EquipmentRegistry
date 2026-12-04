using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Extensions;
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
    /// <returns>A validation error with errors per field, or null when the request is valid.</returns>
    public async Task<OperationError?> ValidateAsync(SaveEquipmentRequest request, CancellationToken ct)
    {
        var fieldErrors = EquipmentFieldRules.Validate(request, clock.GetToday());

        // A missing category is already reported by the field rules.
        if (request.CategoryId is not null && request.CategoryId != Guid.Empty)
        {
            var categoryExists = await categoryRepository.ExistsAsync(request.CategoryId.Value, ct);
            if (!categoryExists)
            {
                fieldErrors.AddError(FieldNames.CategoryId, ErrorMessages.CategoryNotFound);
            }
        }

        if (fieldErrors.Count == 0)
        {
            return null;
        }

        var error = OperationError.Validation(fieldErrors);
        return error;
    }
}
