using System.Text.Json.Serialization;

namespace EquipmentRegistry.Common.Enums;

/// <summary>
/// Lifecycle status of an equipment item. Serialized as text; the declaration order is the logical
/// order used when sorting by status.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<EquipmentStatus>))]
public enum EquipmentStatus
{
    /// <summary>
    /// The item is in stock and available.
    /// </summary>
    InStock,

    /// <summary>
    /// The item is assigned to an employee.
    /// </summary>
    Assigned,

    /// <summary>
    /// The item is being repaired.
    /// </summary>
    InRepair,

    /// <summary>
    /// The item is retired from use.
    /// </summary>
    Retired
}
