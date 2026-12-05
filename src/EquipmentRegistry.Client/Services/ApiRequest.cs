using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentRegistry.Client.Models;
using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Client.Services;

/// <summary>
/// Sends a request to the API and converts the response to an <see cref="ApiResult{T}"/>: the JSON value
/// on success, the ProblemDetails error (Czech message from <c>title</c>, field errors from <c>errors</c>)
/// otherwise, and a general error when the server cannot be reached.
/// </summary>
public static class ApiRequest
{
    /// <summary>
    /// Sends the request and reads the response.
    /// </summary>
    /// <typeparam name="T">Type of the JSON value returned on success.</typeparam>
    /// <param name="send">Sends the HTTP request.</param>
    /// <param name="ct">Cancellation token; a cancelled call throws <see cref="OperationCanceledException"/>.</param>
    /// <returns>The result of the call.</returns>
    public static async Task<ApiResult<T>> SendAsync<T>(Func<Task<HttpResponseMessage>> send, CancellationToken ct)
    {
        try
        {
            using var response = await send();
            if (!response.IsSuccessStatusCode)
            {
                var failure = await ReadFailureAsync<T>(response, ct);
                return failure;
            }

            var value = await response.Content.ReadFromJsonAsync<T>(ct);
            if (value is null)
            {
                var emptyBody = ApiResult<T>.Failure(response.StatusCode, ErrorMessages.UnexpectedError);
                return emptyBody;
            }

            var success = ApiResult<T>.Success(value);
            return success;
        }
        catch (Exception exception) when (IsCommunicationFailure(exception, ct))
        {
            var unexpected = ApiResult<T>.Failure(null, ErrorMessages.UnexpectedError);
            return unexpected;
        }
    }

    // The server could not be reached, sent an unreadable body, or the HttpClient timed out. A cancellation
    // requested by the caller is not a failure and is passed on as an exception.
    private static bool IsCommunicationFailure(Exception exception, CancellationToken ct)
    {
        var isFailure = exception is HttpRequestException or JsonException
            || (exception is OperationCanceledException && !ct.IsCancellationRequested);
        return isFailure;
    }

    private static async Task<ApiResult<T>> ReadFailureAsync<T>(HttpResponseMessage response, CancellationToken ct)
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
