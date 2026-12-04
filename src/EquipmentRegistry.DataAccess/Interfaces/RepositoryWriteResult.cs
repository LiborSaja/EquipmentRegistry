using System.Diagnostics.CodeAnalysis;
using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.DataAccess.Interfaces;

/// <summary>
/// Result of a write to the equipment repository: the outcome and, on success, the stored record.
/// </summary>
public sealed class RepositoryWriteResult
{
    private RepositoryWriteResult(RepositoryWriteStatus status, Equipment? equipment)
    {
        Status = status;
        Equipment = equipment;
    }

    /// <summary>
    /// Outcome of the write.
    /// </summary>
    public RepositoryWriteStatus Status { get; }

    /// <summary>
    /// The record as stored (with the new version); set only on success.
    /// </summary>
    public Equipment? Equipment { get; }

    /// <summary>
    /// True when the change was saved; then <see cref="Equipment"/> is set.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Equipment))]
    public bool IsSuccess
    {
        get
        {
            var isSuccess = Status == RepositoryWriteStatus.Success;
            return isSuccess;
        }
    }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="equipment">The stored record.</param>
    /// <returns>The successful result.</returns>
    public static RepositoryWriteResult Success(Equipment equipment)
    {
        var result = new RepositoryWriteResult(RepositoryWriteStatus.Success, equipment);
        return result;
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="status">Reason of the failure; must not be <see cref="RepositoryWriteStatus.Success"/>.</param>
    /// <returns>The failed result.</returns>
    public static RepositoryWriteResult Failure(RepositoryWriteStatus status)
    {
        var result = new RepositoryWriteResult(status, null);
        return result;
    }
}
