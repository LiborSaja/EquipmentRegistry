using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.Business.Queries;

/// <summary>
/// Filters, searches and sorts equipment records. Shared by the list and the CSV export, so the export
/// contains exactly what the user sees in the table (only without paging).
/// </summary>
public static class EquipmentQueryBuilder
{
    /// <summary>
    /// Applies the filter, the search and the sorting of the query; paging is ignored.
    /// Records are always sorted by the inventory number as the second key, so the order is stable
    /// and no record appears on two pages or is skipped.
    /// </summary>
    /// <param name="items">All records.</param>
    /// <param name="categoryNames">Category names by category Id, used for sorting by the displayed name.</param>
    /// <param name="query">The filter and sorting.</param>
    /// <returns>The matching records in the requested order.</returns>
    public static IReadOnlyList<Equipment> Apply(
        IEnumerable<Equipment> items,
        IReadOnlyDictionary<Guid, string> categoryNames,
        EquipmentQuery query)
    {
        var filtered = Filter(items, query);
        var sorted = Sort(filtered, categoryNames, query.SortBy, query.SortDir);
        var result = sorted.ThenBy(item => item.InventoryNumber, StringComparer.Ordinal).ToList();
        return result;
    }

    /// <summary>
    /// Returns a valid page number: anything below 1 means the first page.
    /// </summary>
    /// <param name="page">The requested page number.</param>
    /// <returns>The page number to use.</returns>
    public static int NormalizePage(int page)
    {
        var normalizedPage = Math.Max(page, 1);
        return normalizedPage;
    }

    /// <summary>
    /// Returns a valid page size: a value below 1 means the default size, a value above the maximum is
    /// reduced to the maximum, so one request can never return the whole data set.
    /// </summary>
    /// <param name="pageSize">The requested page size.</param>
    /// <returns>The page size to use.</returns>
    public static int NormalizePageSize(int pageSize)
    {
        if (pageSize < 1)
        {
            return EquipmentLimits.DefaultPageSize;
        }

        var normalizedPageSize = Math.Min(pageSize, EquipmentLimits.MaxPageSize);
        return normalizedPageSize;
    }

    private static IEnumerable<Equipment> Filter(IEnumerable<Equipment> items, EquipmentQuery query)
    {
        var filtered = items;

        if (!query.IncludeDeleted)
        {
            filtered = filtered.Where(item => !item.IsDeleted);
        }

        if (query.CategoryId is not null)
        {
            filtered = filtered.Where(item => item.CategoryId == query.CategoryId);
        }

        if (query.Status is not null)
        {
            filtered = filtered.Where(item => item.Status == query.Status);
        }

        var searchKey = TextNormalizer.ToSearchKey(TextNormalizer.TrimToNull(query.Search));
        if (searchKey.Length > 0)
        {
            filtered = filtered.Where(item => MatchesSearch(item, searchKey));
        }

        return filtered;
    }

    private static bool MatchesSearch(Equipment item, string searchKey)
    {
        var matches = TextNormalizer.ToSearchKey(item.InventoryNumber).Contains(searchKey, StringComparison.Ordinal)
            || TextNormalizer.ToSearchKey(item.Name).Contains(searchKey, StringComparison.Ordinal);
        return matches;
    }

    private static IOrderedEnumerable<Equipment> Sort(
        IEnumerable<Equipment> items,
        IReadOnlyDictionary<Guid, string> categoryNames,
        EquipmentSortColumn sortBy,
        SortDirection direction)
    {
        var sorted = sortBy switch
        {
            EquipmentSortColumn.Name => OrderBy(items, item => item.Name, CzechComparer.Instance, direction),
            EquipmentSortColumn.Category => OrderBy(
                items, item => categoryNames.GetValueOrDefault(item.CategoryId, string.Empty), CzechComparer.Instance, direction),
            // The enum is declared in its logical order, so its numeric value sorts correctly.
            EquipmentSortColumn.Status => OrderBy(items, item => item.Status, Comparer<EquipmentStatus>.Default, direction),
            EquipmentSortColumn.AssignedTo => OrderByAssignedTo(items, direction),
            // Inventory numbers have a fixed format, so a plain ordinal comparison orders them correctly.
            _ => OrderBy(items, item => item.InventoryNumber, StringComparer.Ordinal, direction)
        };
        return sorted;
    }

    // Records without an assigned employee have no name to compare. They go last in both directions
    // (as in Excel), so sorting by this column always shows the names first.
    private static IOrderedEnumerable<Equipment> OrderByAssignedTo(IEnumerable<Equipment> items, SortDirection direction)
    {
        var emptyLast = items.OrderBy(item => string.IsNullOrEmpty(item.AssignedTo));

        if (direction == SortDirection.Descending)
        {
            var descending = emptyLast.ThenByDescending(item => item.AssignedTo, CzechComparer.Instance);
            return descending;
        }

        var ascending = emptyLast.ThenBy(item => item.AssignedTo, CzechComparer.Instance);
        return ascending;
    }

    private static IOrderedEnumerable<Equipment> OrderBy<TKey>(
        IEnumerable<Equipment> items,
        Func<Equipment, TKey> keySelector,
        IComparer<TKey> comparer,
        SortDirection direction)
    {
        if (direction == SortDirection.Descending)
        {
            var descending = items.OrderByDescending(keySelector, comparer);
            return descending;
        }

        var ascending = items.OrderBy(keySelector, comparer);
        return ascending;
    }
}
