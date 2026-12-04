using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Common.Dto;

namespace EquipmentRegistry.IntegrationTests.Fakes;

// Simulates an unexpected failure (e.g. an unreadable data file) to test the global exception handler.
public sealed class ThrowingCategoryManager : ICategoryManager
{
    public const string SecretDetail = "Sensitive internal detail";

    public Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct)
    {
        throw new InvalidOperationException(SecretDetail);
    }
}
