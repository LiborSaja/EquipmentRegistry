using System.Net.Http.Json;
using System.Text.Json;
using EquipmentRegistry.Client.Models;
using EquipmentRegistry.Common.Constants;

namespace EquipmentRegistry.Client.Services;

/// <summary>
/// Sends a request to the API and converts the response to an <see cref="ApiResult{T}"/>: the JSON value
/// on success, the ProblemDetails error otherwise, and a general error when the server cannot be reached.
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
                var failure = await ProblemDetailsReader.ReadFailureAsync<T>(response, ct);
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
        catch (HttpRequestException)
        {
            var networkError = ApiResult<T>.Failure(null, ErrorMessages.UnexpectedError);
            return networkError;
        }
        catch (JsonException)
        {
            var invalidBody = ApiResult<T>.Failure(null, ErrorMessages.UnexpectedError);
            return invalidBody;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Cancelled by the HttpClient timeout, not by the caller.
            var timeout = ApiResult<T>.Failure(null, ErrorMessages.UnexpectedError);
            return timeout;
        }
    }
}
