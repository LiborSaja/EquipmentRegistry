namespace EquipmentRegistry.Client.Models;

/// <summary>
/// Kind of the message shown instead of the equipment table.
/// </summary>
public enum StateMessageKind
{
    /// <summary>
    /// Data are being loaded.
    /// </summary>
    Loading,

    /// <summary>
    /// Loading failed; the message offers a retry.
    /// </summary>
    Error,

    /// <summary>
    /// No record matches the filter.
    /// </summary>
    Empty
}
