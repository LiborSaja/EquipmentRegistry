namespace EquipmentRegistry.Common.Results;

/// <summary>
/// Kind of an expected operation failure. Deliberately not named after HTTP status codes –
/// the API layer maps it to a response.
/// </summary>
public enum ErrorType
{
    /// <summary>
    /// The input data are invalid; details are in the field errors.
    /// </summary>
    Validation,

    /// <summary>
    /// The requested record does not exist.
    /// </summary>
    NotFound,

    /// <summary>
    /// The operation conflicts with the current state of the record (stale version, forbidden state change).
    /// </summary>
    Conflict
}
