using EquipmentRegistry.Common.Validation;

namespace EquipmentRegistry.Client.Models;

/// <summary>
/// The part of the API's error response (ProblemDetails / ValidationProblemDetails JSON) the client uses.
/// </summary>
public class ProblemResponse
{
    /// <summary>
    /// User-facing (Czech) description of the error.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Error messages per field, keyed by the camelCase API field name; present only for validation errors.
    /// </summary>
    public FieldErrors? Errors { get; set; }
}
