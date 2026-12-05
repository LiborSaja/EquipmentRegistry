using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Business.Mapping;
using EquipmentRegistry.Business.Queries;
using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Business.Validation;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.Common.Helpers;
using EquipmentRegistry.Common.Results;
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
    ICategoryRepository categoryRepository,
    EquipmentValidator validator,
    BusinessClock clock,
    ILogger<EquipmentManager> logger) : IEquipmentManager
{
    /// <inheritdoc />
    public async Task<PagedResult<EquipmentListItemDto>> GetListAsync(EquipmentQuery query, CancellationToken ct)
    {
        var items = await equipmentRepository.GetAllAsync(ct);
        var categories = await categoryRepository.GetAllAsync(ct);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);

        var matching = EquipmentQueryBuilder.Apply(items, categoryNames, query);

        var page = EquipmentQueryBuilder.NormalizePage(query.Page);
        var pageSize = EquipmentQueryBuilder.NormalizePageSize(query.PageSize);
        // long, because a huge page number multiplied by the page size would overflow int.
        var skip = (long)(page - 1) * pageSize;

        List<EquipmentListItemDto> pageItems = [];
        if (skip < matching.Count)
        {
            pageItems = [.. matching
                .Skip((int)skip)
                .Take(pageSize)
                .Select(item => EquipmentMapper.ToListItemDto(item, categoryNames.GetValueOrDefault(item.CategoryId, string.Empty)))];
        }

        var result = new PagedResult<EquipmentListItemDto>
        {
            Items = pageItems,
            TotalCount = matching.Count,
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
        var items = await equipmentRepository.GetAllAsync(ct);

        var highestNumber = 0;
        foreach (var item in items)
        {
            if (InventoryNumberHelper.TryParseNumber(item.InventoryNumber, out var number) && number > highestNumber)
            {
                highestNumber = number;
            }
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
        var validationError = await validator.ValidateAsync(request, ct);
        if (validationError is not null)
        {
            return OperationResult<EquipmentDetailDto>.Failure(validationError);
        }

        var equipment = EquipmentMapper.ToNewEntity(request);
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
        if (request.Version is null)
        {
            return VersionRequired();
        }

        var current = await equipmentRepository.GetByIdAsync(id, ct);
        if (current is null)
        {
            return NotFound();
        }

        if (current.Version != request.Version)
        {
            return VersionConflict(current.InventoryNumber);
        }

        if (current.IsDeleted)
        {
            return Conflict(ErrorMessages.DeletedIsReadOnly);
        }

        var validationError = await validator.ValidateAsync(request, ct);
        if (validationError is not null)
        {
            return OperationResult<EquipmentDetailDto>.Failure(validationError);
        }

        var changed = EquipmentMapper.ApplyRequest(current, request);
        var result = await SaveChangeAsync(changed, request.Version.Value, ct);
        if (result.IsSuccess)
        {
            logger.LogInformation("Updated equipment {InventoryNumber}.", result.Value.InventoryNumber);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> DeleteAsync(Guid id, int? version, CancellationToken ct)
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

        if (current.IsDeleted)
        {
            return Conflict(ErrorMessages.AlreadyDeleted);
        }

        if (current.Status == EquipmentStatus.Assigned)
        {
            return Conflict(ErrorMessages.CannotDeleteAssigned);
        }

        var deleted = current with { IsDeleted = true, DeletedAt = clock.GetNow() };
        var result = await SaveChangeAsync(deleted, version.Value, ct);
        if (result.IsSuccess)
        {
            logger.LogInformation("Cancelled equipment {InventoryNumber}.", result.Value.InventoryNumber);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> RestoreAsync(Guid id, int? version, CancellationToken ct)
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

        if (!current.IsDeleted)
        {
            return Conflict(ErrorMessages.CannotRestoreActive);
        }

        var restored = current with { IsDeleted = false, DeletedAt = null };
        var result = await SaveChangeAsync(restored, version.Value, ct);
        if (result.IsSuccess)
        {
            logger.LogInformation("Restored equipment {InventoryNumber}.", result.Value.InventoryNumber);
        }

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

        var result = Conflict(ErrorMessages.ConcurrencyConflict);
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

    private static OperationResult<EquipmentDetailDto> Conflict(string message)
    {
        var result = OperationResult<EquipmentDetailDto>.Failure(OperationError.Conflict(message));
        return result;
    }
}
