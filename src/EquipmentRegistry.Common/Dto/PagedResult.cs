using System.Text.Json.Serialization;

namespace EquipmentRegistry.Common.Dto;

/// <summary>
/// One page of a list together with the information needed for paging.
/// </summary>
/// <typeparam name="T">Type of the items.</typeparam>
public class PagedResult<T>
{
    /// <summary>
    /// Items on the current page.
    /// </summary>
    public IReadOnlyList<T> Items { get; set; } = [];

    /// <summary>
    /// Number of all records matching the filter, across all pages.
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Current page number starting at 1.
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Number of records on one page.
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Number of pages; computed from the other values, so it is not part of the JSON contract.
    /// </summary>
    [JsonIgnore]
    public int TotalPages
    {
        get
        {
            if (PageSize <= 0)
            {
                return 0;
            }

            var totalPages = (TotalCount + PageSize - 1) / PageSize;
            return totalPages;
        }
    }
}
