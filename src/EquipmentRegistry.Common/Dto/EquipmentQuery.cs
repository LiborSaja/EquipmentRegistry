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
}
