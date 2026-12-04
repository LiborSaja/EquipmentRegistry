namespace EquipmentRegistry.Common.Extensions;

/// <summary>
/// Helpers for collecting error messages per field.
/// </summary>
public static class FieldErrorsExtensions
{
    /// <summary>
    /// Adds an error message to the field, creating the field's list on first use.
    /// </summary>
    /// <param name="fieldErrors">Error messages per field.</param>
    /// <param name="field">The camelCase API field name.</param>
    /// <param name="message">The error message.</param>
    public static void AddError(this Dictionary<string, List<string>> fieldErrors, string field, string message)
    {
        if (!fieldErrors.TryGetValue(field, out var messages))
        {
            messages = [];
            fieldErrors[field] = messages;
        }

        messages.Add(message);
    }
}
