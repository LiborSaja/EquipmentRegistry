using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Business.Mapping;
using EquipmentRegistry.Business.Queries;
using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Business.Validation;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.Common.Results;
using EquipmentRegistry.Common.Validation;
using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.DataAccess.Interfaces;
using Microsoft.Extensions.Logging;

namespace EquipmentRegistry.Business.Managers;

/// <summary>
/// Business logic for equipment: validation, business rules, soft delete and optimistic concurrency.
/// </summary>
/// <remarks>
/// Update, delete and restore check in this order: missing version → record not found → stale version →
/// state rules (cancelled record, assigned equipment) → write. The stale version goes before the state
/// rules: when someone else changed the record, a state message would be based on outdated data, while
/// "reload the data" is the right advice. The repository checks the version again under its lock while
/// writing, so a change made after these checks is still detected.
/// </remarks>
public class EquipmentManager(
    IEquipmentRepository equipmentRepository,
    EquipmentValidator validator,
    BusinessClock clock,
    ILogger<EquipmentManager> logger) : IEquipmentManager
{
    /// <inheritdoc />
    public async Task<PagedResult<EquipmentListItemDto>> GetListAsync(EquipmentQuery query, CancellationToken ct)
    {
        var page = Paging.NormalizePage(query.Page);
        var pageSize = Paging.NormalizePageSize(query.PageSize);
        var skip = Paging.GetSkip(page, pageSize);

        var found = await equipmentRepository.SearchAsync(query, skip, pageSize, ct);

        var result = new PagedResult<EquipmentListItemDto>
        {
            Items = [.. found.Items.Select(EquipmentMapper.ToListItemDto)],
            TotalCount = found.TotalCount,
            Page = page,
            PageSize = pageSize
        };
        return result;
    }

    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var equipment = await equipmentRepository.GetByIdAsync(id, ct);
        if (equipment is null)
        {
            return NotFound();
        }

        var result = OperationResult<EquipmentDetailDto>.Success(EquipmentMapper.ToDetailDto(equipment));
        return result;
    }

    /// <inheritdoc />
    public async Task<NextInventoryNumberDto> GetNextInventoryNumberAsync(CancellationToken ct)
    {
        var highestInventoryNumber = await equipmentRepository.GetHighestInventoryNumberAsync(ct);

        var highestNumber = 0;
        if (InventoryNumberHelper.TryParseNumber(highestInventoryNumber, out var number))
        {
            highestNumber = number;
        }

        // Gaps below the highest number are not searched: the suggestion stays predictable
        // (always after the newest record) and when the numbers run out the user enters one manually.
        string? nextInventoryNumber = null;
        if (highestNumber < EquipmentLimits.MaxInventoryNumber)
        {
            nextInventoryNumber = InventoryNumberHelper.Format(highestNumber + 1);
        }

        var result = new NextInventoryNumberDto { InventoryNumber = nextInventoryNumber };
        return result;
    }

    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> CreateAsync(SaveEquipmentRequest request, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsSuccess)
        {
            return OperationResult<EquipmentDetailDto>.Failure(validation.Error);
        }

        var equipment = EquipmentMapper.ToNewEntity(validation.Value) with { UpdatedAt = clock.GetNow() };
        var writeResult = await equipmentRepository.AddAsync(equipment, ct);
        if (!writeResult.IsSuccess)
        {
            return WriteFailure(writeResult.Status, equipment.InventoryNumber);
        }

        logger.LogInformation("Created equipment {InventoryNumber}.", writeResult.Equipment.InventoryNumber);

        var result = OperationResult<EquipmentDetailDto>.Success(EquipmentMapper.ToDetailDto(writeResult.Equipment));
        return result;
    }

    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> UpdateAsync(
        Guid id, SaveEquipmentRequest request, CancellationToken ct)
    {
        var result = await ModifyAsync(id, request.Version, current => ApplyUpdateAsync(current, request, ct), "Updated", ct);
        return result;
    }

    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> DeleteAsync(Guid id, int? version, CancellationToken ct)
    {
        var result = await ModifyAsync(id, version, current => Task.FromResult(ApplyDelete(current)), "Cancelled", ct);
        return result;
    }

    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> RestoreAsync(Guid id, int? version, CancellationToken ct)
    {
        var result = await ModifyAsync(id, version, current => Task.FromResult(ApplyRestore(current)), "Restored", ct);
        return result;
    }

    // The common flow of every change of an existing record, in the order described on the class:
    // missing version, record not found, stale version, then the operation's own rules and the write.
    private async Task<OperationResult<EquipmentDetailDto>> ModifyAsync(
        Guid id,
        int? version,
        Func<Equipment, Task<OperationResult<Equipment>>> change,
        string action,
        CancellationToken ct)
    {
        if (version is null)
        {
            return VersionRequired();
        }

        var current = await equipmentRepository.GetByIdAsync(id, ct);
        if (current is null)
        {
            return NotFound();
        }

        if (current.Version != version)
        {
            return VersionConflict(current.InventoryNumber);
        }

        var changeResult = await change(current);
        if (!changeResult.IsSuccess)
        {
            return OperationResult<EquipmentDetailDto>.Failure(changeResult.Error);
        }

        var changed = changeResult.Value with { UpdatedAt = clock.GetNow() };
        var result = await SaveChangeAsync(changed, version.Value, ct);
        if (result.IsSuccess)
        {
            logger.LogInformation("{Action} equipment {InventoryNumber}.", action, result.Value.InventoryNumber);
        }

        return result;
    }

    private async Task<OperationResult<Equipment>> ApplyUpdateAsync(
        Equipment current, SaveEquipmentRequest request, CancellationToken ct)
    {
        var blocker = EquipmentStateRules.GetEditBlocker(current.IsDeleted);
        if (blocker is not null)
        {
            return Rejected(blocker);
        }

        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsSuccess)
        {
            return OperationResult<Equipment>.Failure(validation.Error);
        }

        var updated = EquipmentMapper.ApplyValues(current, validation.Value);
        var result = OperationResult<Equipment>.Success(updated);
        return result;
    }

    private OperationResult<Equipment> ApplyDelete(Equipment current)
    {
        var blocker = EquipmentStateRules.GetDeleteBlocker(current.Status, current.IsDeleted);
        if (blocker is not null)
        {
            return Rejected(blocker);
        }

        var deleted = current with { IsDeleted = true, DeletedAt = clock.GetNow() };
        var result = OperationResult<Equipment>.Success(deleted);
        return result;
    }

    private static OperationResult<Equipment> ApplyRestore(Equipment current)
    {
        var blocker = EquipmentStateRules.GetRestoreBlocker(current.IsDeleted);
        if (blocker is not null)
        {
            return Rejected(blocker);
        }

        var restored = current with { IsDeleted = false, DeletedAt = null };
        var result = OperationResult<Equipment>.Success(restored);
        return result;
    }

    private static OperationResult<Equipment> Rejected(string message)
    {
        var result = OperationResult<Equipment>.Failure(OperationError.Conflict(message));
        return result;
    }

    private async Task<OperationResult<EquipmentDetailDto>> SaveChangeAsync(
        Equipment changed, int expectedVersion, CancellationToken ct)
    {
        var writeResult = await equipmentRepository.UpdateAsync(changed, expectedVersion, ct);
        if (!writeResult.IsSuccess)
        {
            return WriteFailure(writeResult.Status, changed.InventoryNumber);
        }

        var result = OperationResult<EquipmentDetailDto>.Success(EquipmentMapper.ToDetailDto(writeResult.Equipment));
        return result;
    }

    private OperationResult<EquipmentDetailDto> WriteFailure(RepositoryWriteStatus status, string inventoryNumber)
    {
        var result = status switch
        {
            RepositoryWriteStatus.NotFound => NotFound(),
            RepositoryWriteStatus.VersionConflict => VersionConflict(inventoryNumber),
            // A duplicate is an input error the user can fix in the form, so it is reported at the field.
            RepositoryWriteStatus.DuplicateInventoryNumber => OperationResult<EquipmentDetailDto>.Failure(
                OperationError.Validation(FieldNames.InventoryNumber, ErrorMessages.InventoryNumberDuplicate)),
            _ => throw new InvalidOperationException($"Unexpected repository write status {status}.")
        };
        return result;
    }

    private OperationResult<EquipmentDetailDto> VersionConflict(string inventoryNumber)
    {
        logger.LogWarning("Rejected a change of equipment {InventoryNumber} with a stale version.", inventoryNumber);

        var result = OperationResult<EquipmentDetailDto>.Failure(OperationError.Conflict(ErrorMessages.ConcurrencyConflict));
        return result;
    }

    private static OperationResult<EquipmentDetailDto> VersionRequired()
    {
        var result = OperationResult<EquipmentDetailDto>.Failure(
            OperationError.Validation(FieldNames.Version, ErrorMessages.VersionRequired));
        return result;
    }

    private static OperationResult<EquipmentDetailDto> NotFound()
    {
        var result = OperationResult<EquipmentDetailDto>.Failure(OperationError.NotFound(ErrorMessages.EquipmentNotFound));
        return result;
    }
}
