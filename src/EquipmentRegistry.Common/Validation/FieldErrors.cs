namespace EquipmentRegistry.Common.Validation;

/// <summary>
/// Error messages per field, keyed by the camelCase API field name (see <c>FieldNames</c>). One type is used
/// by the shared field rules, by the server's operation errors and by the client's API results; in JSON it
/// is the <c>errors</c> object of ValidationProblemDetails.
/// </summary>
public sealed class FieldErrors : Dictionary<string, List<string>>
{
    /// <summary>
    /// Adds an error message to the field, creating the field's list on first use.
    /// </summary>
    /// <param name="field">The camelCase API field name.</param>
    /// <param name="message">The error message.</param>
    public void AddError(string field, string message)
    {
        if (!TryGetValue(field, out var messages))
        {
            messages = [];
            this[field] = messages;
        }

        messages.Add(message);
    }
}
