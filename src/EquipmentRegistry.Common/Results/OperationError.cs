using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Common.Results;

/// <summary>
/// Describes why an operation failed: error type, user-facing message and optional errors per field.
/// </summary>
public sealed class OperationError
{
    private static readonly IReadOnlyDictionary<string, string[]> NoFieldErrors = new Dictionary<string, string[]>();

    private OperationError(ErrorType type, string message, IReadOnlyDictionary<string, string[]> fieldErrors)
    {
        Type = type;
        Message = message;
        FieldErrors = fieldErrors;
    }

    /// <summary>
    /// Kind of the failure.
    /// </summary>
    public ErrorType Type { get; }

    /// <summary>
    /// User-facing (Czech) description of the failure.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Error messages per field, keyed by the camelCase API field name (see <see cref="FieldNames"/>).
    /// Empty for errors that do not relate to a specific field.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; }

    /// <summary>
    /// Creates a validation error from errors collected per field.
    /// </summary>
    /// <param name="fieldErrors">Error messages per field.</param>
    /// <returns>The validation error.</returns>
    public static OperationError Validation(IReadOnlyDictionary<string, List<string>> fieldErrors)
    {
        var errors = fieldErrors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var error = new OperationError(ErrorType.Validation, ErrorMessages.ValidationFailed, errors);
        return error;
    }

    /// <summary>
    /// Creates a validation error for a single field.
    /// </summary>
    /// <param name="field">The camelCase API field name.</param>
    /// <param name="message">The error message shown at the field.</param>
    /// <returns>The validation error.</returns>
    public static OperationError Validation(string field, string message)
    {
        var errors = new Dictionary<string, string[]>
        {
            [field] = [message]
        };
        var error = new OperationError(ErrorType.Validation, ErrorMessages.ValidationFailed, errors);
        return error;
    }

    /// <summary>
    /// Creates an error saying that the requested record does not exist.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <returns>The not-found error.</returns>
    public static OperationError NotFound(string message)
    {
        var error = new OperationError(ErrorType.NotFound, message, NoFieldErrors);
        return error;
    }

    /// <summary>
    /// Creates an error saying that the operation conflicts with the current state of the record.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <returns>The conflict error.</returns>
    public static OperationError Conflict(string message)
    {
        var error = new OperationError(ErrorType.Conflict, message, NoFieldErrors);
        return error;
    }
}
