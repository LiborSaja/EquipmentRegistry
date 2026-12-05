using System.Net.Http.Json;
using EquipmentRegistry.Client.Models;
using EquipmentRegistry.Common.Dto;

namespace EquipmentRegistry.Client.Services;

/// <summary>
/// Calls the equipment API: list, detail, next inventory number, create, update, cancel (soft delete),
/// restore and the CSV export URL.
/// </summary>
public class EquipmentApiClient(HttpClient httpClient)
{
    private const string BaseUrl = "api/equipment";

    /// <summary>
    /// Loads one page of the filtered and sorted list.
    /// </summary>
    /// <param name="query">Filter, sorting and paging.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or the error.</returns>
    public async Task<ApiResult<PagedResult<EquipmentListItemDto>>> GetListAsync(
        EquipmentQuery query, CancellationToken ct = default)
    {
        var url = $"{BaseUrl}?{BuildQueryString(query, includePaging: true)}";
        var result = await ApiRequest.SendAsync<PagedResult<EquipmentListItemDto>>(
            () => httpClient.GetAsync(url, ct), ct);
        return result;
    }

    /// <summary>
    /// Loads the detail of a record, including a cancelled one.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The record, or the error (e.g. 404).</returns>
    public async Task<ApiResult<EquipmentDetailDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var result = await ApiRequest.SendAsync<EquipmentDetailDto>(
            () => httpClient.GetAsync($"{BaseUrl}/{id}", ct), ct);
        return result;
    }

    /// <summary>
    /// Loads the suggested inventory number for a new record.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The suggestion (its number is null when no number is left), or the error.</returns>
    public async Task<ApiResult<NextInventoryNumberDto>> GetNextInventoryNumberAsync(CancellationToken ct = default)
    {
        var result = await ApiRequest.SendAsync<NextInventoryNumberDto>(
            () => httpClient.GetAsync($"{BaseUrl}/next-inventory-number", ct), ct);
        return result;
    }

    /// <summary>
    /// Creates a new record.
    /// </summary>
    /// <param name="request">Values of the new record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created record, or the error (e.g. 400 with field errors).</returns>
    public async Task<ApiResult<EquipmentDetailDto>> CreateAsync(
        SaveEquipmentRequest request, CancellationToken ct = default)
    {
        var result = await ApiRequest.SendAsync<EquipmentDetailDto>(
            () => httpClient.PostAsJsonAsync(BaseUrl, request, ct), ct);
        return result;
    }

    /// <summary>
    /// Updates a record; the request must contain the version loaded by the client.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="request">New values including the version.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated record, or the error (400 / 404 / 409).</returns>
    public async Task<ApiResult<EquipmentDetailDto>> UpdateAsync(
        Guid id, SaveEquipmentRequest request, CancellationToken ct = default)
    {
        var result = await ApiRequest.SendAsync<EquipmentDetailDto>(
            () => httpClient.PutAsJsonAsync($"{BaseUrl}/{id}", request, ct), ct);
        return result;
    }

    /// <summary>
    /// Cancels a record (soft delete).
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="version">The version loaded by the client.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The cancelled record, or the error (e.g. 409 for assigned equipment or a stale version).</returns>
    public async Task<ApiResult<EquipmentDetailDto>> DeleteAsync(Guid id, int version, CancellationToken ct = default)
    {
        var result = await ApiRequest.SendAsync<EquipmentDetailDto>(
            () => httpClient.DeleteAsync($"{BaseUrl}/{id}?version={version}", ct), ct);
        return result;
    }

    /// <summary>
    /// Restores a cancelled record.
    /// </summary>
    /// <param name="id">Identifier of the record.</param>
    /// <param name="version">The version loaded by the client.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The restored record, or the error (e.g. 409 for a stale version).</returns>
    public async Task<ApiResult<EquipmentDetailDto>> RestoreAsync(Guid id, int version, CancellationToken ct = default)
    {
        var result = await ApiRequest.SendAsync<EquipmentDetailDto>(
            () => httpClient.PostAsync($"{BaseUrl}/{id}/restore?version={version}", null, ct), ct);
        return result;
    }

    /// <summary>
    /// Returns the URL of the CSV export with the same filter and sorting as the list (without paging),
    /// used as a plain download link.
    /// </summary>
    /// <param name="query">Filter and sorting.</param>
    /// <returns>The URL relative to the application base address.</returns>
    public string GetExportUrl(EquipmentQuery query)
    {
        var url = $"{BaseUrl}/export?{BuildQueryString(query, includePaging: false)}";
        return url;
    }

    // Only the filters that are set are sent; the server uses its defaults for the rest.
    private static string BuildQueryString(EquipmentQuery query, bool includePaging)
    {
        var parameters = new List<string>();
        if (includePaging)
        {
            parameters.Add($"page={query.Page}");
            parameters.Add($"pageSize={query.PageSize}");
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            parameters.Add($"search={Uri.EscapeDataString(query.Search.Trim())}");
        }

        if (query.CategoryId.HasValue)
        {
            parameters.Add($"categoryId={query.CategoryId.Value}");
        }

        if (query.Status.HasValue)
        {
            parameters.Add($"status={query.Status.Value}");
        }

        if (query.IncludeDeleted)
        {
            parameters.Add("includeDeleted=true");
        }

        if (query.SortBy.HasValue)
        {
            parameters.Add($"sortBy={query.SortBy.Value}");
        }

        parameters.Add($"sortDir={query.SortDir}");

        var queryString = string.Join("&", parameters);
        return queryString;
    }
}
