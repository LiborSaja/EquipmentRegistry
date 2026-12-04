namespace EquipmentRegistry.DataAccess.Interfaces;

/// <summary>
/// Outcome of a write to the equipment repository. The Business layer maps it to an operation result.
/// </summary>
public enum RepositoryWriteStatus
{
    /// <summary>
    /// The change was saved.
    /// </summary>
    Success,

    /// <summary>
    /// The record to update does not exist.
    /// </summary>
    NotFound,

    /// <summary>
    /// The stored version differs from the expected one – someone else changed the record meanwhile.
    /// </summary>
    VersionConflict,

    /// <summary>
    /// Another record (active or deleted) already has the same inventory number.
    /// </summary>
    DuplicateInventoryNumber
}
