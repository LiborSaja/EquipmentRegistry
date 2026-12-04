using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace EquipmentRegistry.Client.Models;

/// <summary>
/// Result of an API call: either the returned value, or a user-facing (Czech) error message with
/// optional errors per field. Expected failures (400, 404, 409) and network errors are returned
/// as a result, so the UI can show them without handling exceptions.
/// </summary>
/// <typeparam name="T">Type of the value returned on success.</typeparam>
public sealed class ApiResult<T>
{
    private static readonly IReadOnlyDictionary<string, string[]> NoFieldErrors = new Dictionary<string, string[]>();

    private ApiResult(
        T? value, HttpStatusCode? statusCode, string? errorMessage, IReadOnlyDictionary<string, string[]> fieldErrors)
    {
        Value = value;
        StatusCode = statusCode;
        ErrorMessage = errorMessage;
        FieldErrors = fieldErrors;
        IsSuccess = errorMessage is null;
    }

    /// <summary>
    /// True when the call succeeded; then <see cref="Value"/> is set, otherwise <see cref="ErrorMessage"/> is set.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(ErrorMessage))]
    public bool IsSuccess { get; }

    /// <summary>
    /// The value returned by the API on success.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// HTTP status code of a failed call; null when the server could not be reached.
    /// </summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>
    /// User-facing (Czech) description of the failure.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Error messages per field, keyed by the camelCase API field name. Empty unless the API returned
    /// validation errors.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="value">The value returned by the API.</param>
    /// <returns>The successful result.</returns>
    public static ApiResult<T> Success(T value)
    {
        var result = new ApiResult<T>(value, null, null, NoFieldErrors);
        return result;
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="statusCode">HTTP status code; null when the server could not be reached.</param>
    /// <param name="errorMessage">User-facing (Czech) description of the failure.</param>
    /// <param name="fieldErrors">Error messages per field; null when there are none.</param>
    /// <returns>The failed result.</returns>
    public static ApiResult<T> Failure(
        HttpStatusCode? statusCode, string errorMessage, IReadOnlyDictionary<string, string[]>? fieldErrors = null)
    {
        var result = new ApiResult<T>(default, statusCode, errorMessage, fieldErrors ?? NoFieldErrors);
        return result;
    }
}
