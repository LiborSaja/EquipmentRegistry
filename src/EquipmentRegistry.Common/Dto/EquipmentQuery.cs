using System.Globalization;
using System.Text.Json;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// Filter, sorting and paging of the equipment list. The CSV export uses the same filter and sorting
/// but ignores paging. Property names match the query string parameters.
/// </summary>
public class EquipmentQuery
{
    /// <summary>
    /// Page number starting at 1.
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Number of records on one page.
    /// </summary>
    public int PageSize { get; set; } = EquipmentLimits.DefaultPageSize;

    /// <summary>
    /// Text searched in the inventory number and name, ignoring case and diacritics.
    /// </summary>
    public string? Search { get; set; }

    /// <summary>
    /// Only records of this category; null for all categories.
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// Only records in this status; null for all statuses.
    /// </summary>
    public EquipmentStatus? Status { get; set; }

    /// <summary>
    /// True to include cancelled (soft deleted) records.
    /// </summary>
    public bool IncludeDeleted { get; set; }

    /// <summary>
    /// Column to sort by; null for the default order by inventory number.
    /// </summary>
    public EquipmentSortColumn? SortBy { get; set; }

    /// <summary>
    /// Sort direction (query string parameter <c>sortDir</c>).
    /// </summary>
    public SortDirection SortDir { get; set; } = SortDirection.Ascending;

    /// <summary>
    /// Builds the query string of the list request: paging, filter and sorting. Only the values that are set
    /// are sent; the server uses its defaults for the rest.
    /// </summary>
    /// <returns>The query string without the leading question mark.</returns>
    public string ToQueryString()
    {
        List<string> parameters =
        [
            Parameter(nameof(Page), Page.ToString(CultureInfo.InvariantCulture)),
            Parameter(nameof(PageSize), PageSize.ToString(CultureInfo.InvariantCulture)),
            .. GetFilterParameters()
        ];
        var queryString = string.Join("&", parameters);
        return queryString;
    }

    /// <summary>
    /// Builds the query string of the export request: the same filter and sorting as the list, without paging.
    /// </summary>
    /// <returns>The query string without the leading question mark.</returns>
    public string ToFilterQueryString()
    {
        var queryString = string.Join("&", GetFilterParameters());
        return queryString;
    }

    private List<string> GetFilterParameters()
    {
        var parameters = new List<string>();

        var search = Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            parameters.Add(Parameter(nameof(Search), search));
        }

        if (CategoryId.HasValue)
        {
            parameters.Add(Parameter(nameof(CategoryId), CategoryId.Value.ToString()));
        }

        if (Status.HasValue)
        {
            parameters.Add(Parameter(nameof(Status), Status.Value.ToString()));
        }

        if (IncludeDeleted)
        {
            parameters.Add(Parameter(nameof(IncludeDeleted), "true"));
        }

        if (SortBy.HasValue)
        {
            parameters.Add(Parameter(nameof(SortBy), SortBy.Value.ToString()));
        }

        parameters.Add(Parameter(nameof(SortDir), SortDir.ToString()));
        return parameters;
    }

    // The parameter name is the property name in camelCase, the same convention the API uses everywhere.
    private static string Parameter(string propertyName, string value)
    {
        var name = JsonNamingPolicy.CamelCase.ConvertName(propertyName);
        var parameter = $"{name}={Uri.EscapeDataString(value)}";
        return parameter;
    }
}
