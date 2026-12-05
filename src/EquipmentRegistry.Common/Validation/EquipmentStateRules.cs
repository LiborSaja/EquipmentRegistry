using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Enums;

namespace EquipmentRegistry.Common.Validation;

/// <summary>
/// Rules that depend on the current state of a record (cancelled, assigned). The server enforces them;
/// the client uses the same rules to explain right away why an action is not possible.
/// </summary>
public static class EquipmentStateRules
{
    /// <summary>
    /// Returns why the record cannot be edited.
    /// </summary>
    /// <param name="isDeleted">True when the record is cancelled.</param>
    /// <returns>The user-facing reason, or null when the record can be edited.</returns>
    public static string? GetEditBlocker(bool isDeleted)
    {
        var blocker = isDeleted ? ErrorMessages.DeletedIsReadOnly : null;
        return blocker;
    }

    /// <summary>
    /// Returns why the record cannot be cancelled (soft deleted).
    /// </summary>
    /// <param name="status">Current status of the record.</param>
    /// <param name="isDeleted">True when the record is already cancelled.</param>
    /// <returns>The user-facing reason, or null when the record can be cancelled.</returns>
    public static string? GetDeleteBlocker(EquipmentStatus status, bool isDeleted)
    {
        if (isDeleted)
        {
            return ErrorMessages.AlreadyDeleted;
        }

        if (status == EquipmentStatus.Assigned)
        {
            return ErrorMessages.CannotDeleteAssigned;
        }

        return null;
    }

    /// <summary>
    /// Returns why the record cannot be restored.
    /// </summary>
    /// <param name="isDeleted">True when the record is cancelled.</param>
    /// <returns>The user-facing reason, or null when the record can be restored.</returns>
    public static string? GetRestoreBlocker(bool isDeleted)
    {
        var blocker = isDeleted ? null : ErrorMessages.CannotRestoreActive;
        return blocker;
    }
}
