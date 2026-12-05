namespace EquipmentRegistry.DataAccess.Interfaces;

/// <summary>
/// One page of a search together with the number of all matching records.
/// </summary>
public sealed class EquipmentSearchResult
{
    /// <summary>
    /// Rows on the requested page, in the requested order.
    /// </summary>
    public required IReadOnlyList<EquipmentRow> Items { get; init; }

    /// <summary>
    /// Number of all records matching the filter, across all pages.
    /// </summary>
    public required int TotalCount { get; init; }
}
