using System.Net;
using System.Text.Json;
using EquipmentRegistry.Client.Models;
using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Client.Services;

/// <summary>
/// Converts a failed API response (ProblemDetails / ValidationProblemDetails JSON) to a failed <see cref="ApiResult{T}"/>
/// with the Czech message from <c>title</c> and the field errors from <c>errors</c>.
/// </summary>
public static class ProblemDetailsReader
{
    /// <summary>
    /// Reads the error from a failed response.
    /// </summary>
    /// <typeparam name="T">Type of the value the call would return on success.</typeparam>
    /// <param name="response">The failed response.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The failed result.</returns>
    public static async Task<ApiResult<T>> ReadFailureAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var statusCode = response.StatusCode;

        // Server errors are reported with the general message only, whatever the body contains.
        if (statusCode >= HttpStatusCode.InternalServerError)
        {
            var serverError = ApiResult<T>.Failure(statusCode, ErrorMessages.UnexpectedError);
            return serverError;
        }

        var problem = await TryReadProblemAsync(response, ct);
        var message = string.IsNullOrWhiteSpace(problem?.Title) ? ErrorMessages.UnexpectedError : problem.Title;
        var failure = ApiResult<T>.Failure(statusCode, message, problem?.Errors);
        return failure;
    }

    private static async Task<ProblemResponse?> TryReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var json = await response.Content.ReadAsStringAsync(ct);
        try
        {
            var problem = JsonSerializer.Deserialize<ProblemResponse>(json, JsonSerializerOptions.Web);
            return problem;
        }
        catch (JsonException)
        {
            // The body is not ProblemDetails JSON (e.g. empty); the caller falls back to the general message.
            return null;
        }
    }
}
