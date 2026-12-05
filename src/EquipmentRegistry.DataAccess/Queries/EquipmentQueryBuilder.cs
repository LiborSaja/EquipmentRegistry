using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.DataAccess.Queries;

/// <summary>
/// Filters, searches and sorts equipment rows in memory for the JSON repository. A database repository
/// does the same in its query (WHERE, ORDER BY with a Czech, accent-insensitive collation).
/// </summary>
public static class EquipmentQueryBuilder
{
    /// <summary>
    /// Applies the filter, the search and the sorting of the query; paging is ignored.
    /// Rows are always sorted by the inventory number as the second key, so the order is stable
    /// and no record appears on two pages or is skipped.
    /// </summary>
    /// <param name="rows">All rows.</param>
    /// <param name="query">The filter and sorting.</param>
    /// <returns>The matching rows in the requested order.</returns>
    public static IReadOnlyList<EquipmentRow> Apply(IEnumerable<EquipmentRow> rows, EquipmentQuery query)
    {
        var filtered = Filter(rows, query);
        var sorted = Sort(filtered, query.SortBy, query.SortDir);
        var result = sorted.ThenBy(row => row.Equipment.InventoryNumber, StringComparer.Ordinal).ToList();
        return result;
    }

    private static IEnumerable<EquipmentRow> Filter(IEnumerable<EquipmentRow> rows, EquipmentQuery query)
    {
        var filtered = rows;

        if (!query.IncludeDeleted)
        {
            filtered = filtered.Where(row => !row.Equipment.IsDeleted);
        }

        if (query.CategoryId is not null)
        {
            filtered = filtered.Where(row => row.Equipment.CategoryId == query.CategoryId);
        }

        if (query.Status is not null)
        {
            filtered = filtered.Where(row => row.Equipment.Status == query.Status);
        }

        var searchKey = TextNormalizer.ToSearchKey(TextNormalizer.TrimToNull(query.Search));
        if (searchKey.Length > 0)
        {
            filtered = filtered.Where(row => MatchesSearch(row, searchKey));
        }

        return filtered;
    }

    private static bool MatchesSearch(EquipmentRow row, string searchKey)
    {
        var matches = TextNormalizer.ToSearchKey(row.Equipment.InventoryNumber).Contains(searchKey, StringComparison.Ordinal)
            || TextNormalizer.ToSearchKey(row.Equipment.Name).Contains(searchKey, StringComparison.Ordinal);
        return matches;
    }

    private static IOrderedEnumerable<EquipmentRow> Sort(
        IEnumerable<EquipmentRow> rows,
        EquipmentSortColumn? sortBy,
        SortDirection direction)
    {
        var sorted = sortBy switch
        {
            EquipmentSortColumn.Name => OrderBy(rows, row => row.Equipment.Name, CzechComparer.Instance, direction),
            EquipmentSortColumn.Category => OrderBy(rows, row => row.CategoryName, CzechComparer.Instance, direction),
            // The enum is declared in its logical order, so its numeric value sorts correctly.
            EquipmentSortColumn.Status => OrderBy(rows, row => row.Equipment.Status, Comparer<EquipmentStatus>.Default, direction),
            EquipmentSortColumn.AssignedTo => OrderByAssignedTo(rows, direction),
            // The default order (also for no column chosen). Inventory numbers have a fixed format,
            // so a plain ordinal comparison orders them correctly.
            _ => OrderBy(rows, row => row.Equipment.InventoryNumber, StringComparer.Ordinal, direction)
        };
        return sorted;
    }

    // Records without an assigned employee have no name to compare. They go last in both directions
    // (as in Excel), so sorting by this column always shows the names first.
    private static IOrderedEnumerable<EquipmentRow> OrderByAssignedTo(IEnumerable<EquipmentRow> rows, SortDirection direction)
    {
        var emptyLast = rows.OrderBy(row => string.IsNullOrEmpty(row.Equipment.AssignedTo));

        if (direction == SortDirection.Descending)
        {
            var descending = emptyLast.ThenByDescending(row => row.Equipment.AssignedTo, CzechComparer.Instance);
            return descending;
        }

        var ascending = emptyLast.ThenBy(row => row.Equipment.AssignedTo, CzechComparer.Instance);
        return ascending;
    }

    private static IOrderedEnumerable<EquipmentRow> OrderBy<TKey>(
        IEnumerable<EquipmentRow> rows,
        Func<EquipmentRow, TKey> keySelector,
        IComparer<TKey> comparer,
        SortDirection direction)
    {
        if (direction == SortDirection.Descending)
        {
            var descending = rows.OrderByDescending(keySelector, comparer);
            return descending;
        }

        var ascending = rows.OrderBy(keySelector, comparer);
        return ascending;
    }
}
