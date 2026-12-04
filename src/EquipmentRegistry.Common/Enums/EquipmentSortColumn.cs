namespace EquipmentRegistry.Common.Enums;

/// <summary>
/// Column by which the equipment list can be sorted.
/// </summary>
public enum EquipmentSortColumn
{
    /// <summary>
    /// Sort by inventory number.
    /// </summary>
    InventoryNumber,

    /// <summary>
    /// Sort by equipment name.
    /// </summary>
    Name,

    /// <summary>
    /// Sort by the displayed category name.
    /// </summary>
    Category,

    /// <summary>
    /// Sort by status in its logical order.
    /// </summary>
    Status,

    /// <summary>
    /// Sort by the name of the employee the item is assigned to.
    /// </summary>
    AssignedTo
}
