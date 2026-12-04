namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// Case-insensitive string comparer using Czech collation: "ch" sorts after "h", "č" after "c" and so on.
/// </summary>
public static class CzechComparer
{
    /// <summary>
    /// The shared comparer instance.
    /// </summary>
    public static readonly StringComparer Instance = StringComparer.Create(CzechCulture.Culture, ignoreCase: true);
}
