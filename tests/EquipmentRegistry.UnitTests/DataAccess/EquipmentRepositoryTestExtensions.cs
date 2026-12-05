using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.DataAccess.Entities;
using EquipmentRegistry.DataAccess.Interfaces;

namespace EquipmentRegistry.UnitTests.DataAccess;

internal static class EquipmentRepositoryTestExtensions
{
    // All records including the deleted ones, read through the public search like any other caller.
    public static async Task<IReadOnlyList<Equipment>> GetAllRecordsAsync(this IEquipmentRepository repository)
    {
        var rows = await repository.SearchAllAsync(new EquipmentQuery { IncludeDeleted = true }, CancellationToken.None);
        var records = rows.Select(row => row.Equipment).ToList();
        return records;
    }
}
