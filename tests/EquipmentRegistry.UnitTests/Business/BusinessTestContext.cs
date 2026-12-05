using EquipmentRegistry.Business.Managers;
using EquipmentRegistry.Business.Options;
using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Business.Validation;
using EquipmentRegistry.DataAccess.Repositories;
using EquipmentRegistry.UnitTests.DataAccess;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace EquipmentRegistry.UnitTests.Business;

// The Business layer over the real JSON repositories working on a temp copy of the base data set.
// "Now" is 3. 12. 2026 11:00 in Prague – the date the test data were prepared for.
internal sealed class BusinessTestContext : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    public static readonly Guid Inv0001Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000001");
    public static readonly Guid Inv0002Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000002");
    public static readonly Guid Inv0033Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000033");
    public static readonly Guid Inv0034Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000034");
    public static readonly Guid Inv0036Id = Guid.Parse("a1b2c3d4-0000-4000-8000-000000000036");
    public static readonly Guid NotebookCategoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000001");
    public static readonly Guid MonitorCategoryId = Guid.Parse("6f1f6d0c-1b1e-4c55-9a0a-000000000002");

    private readonly TestDataDirectory _directory;

    private BusinessTestContext(
        TestDataDirectory directory,
        JsonEquipmentRepository equipmentRepository,
        JsonCategoryRepository categoryRepository)
    {
        _directory = directory;
        EquipmentRepository = equipmentRepository;
        CategoryRepository = categoryRepository;
        TimeProvider = new FakeTimeProvider(Now);
        Clock = CreateClock(TimeProvider);
        Validator = new EquipmentValidator(categoryRepository, Clock);
        EquipmentManager = new EquipmentManager(
            equipmentRepository, categoryRepository, Validator, Clock, NullLogger<EquipmentManager>.Instance);
        CategoryManager = new CategoryManager(categoryRepository);
        ExportManager = new EquipmentExportManager(equipmentRepository, categoryRepository, Clock);
    }

    public JsonEquipmentRepository EquipmentRepository { get; }

    public JsonCategoryRepository CategoryRepository { get; }

    public FakeTimeProvider TimeProvider { get; }

    public BusinessClock Clock { get; }

    public EquipmentValidator Validator { get; }

    public EquipmentManager EquipmentManager { get; }

    public CategoryManager CategoryManager { get; }

    public EquipmentExportManager ExportManager { get; }

    public static async Task<BusinessTestContext> CreateAsync()
    {
        var context = await CreateAsync(TestDataDirectory.CreateWithBaseData());
        return context;
    }

    public static async Task<BusinessTestContext> CreateEmptyAsync()
    {
        var context = await CreateAsync(TestDataDirectory.CreateEmpty());
        return context;
    }

    private static async Task<BusinessTestContext> CreateAsync(TestDataDirectory directory)
    {
        var equipmentRepository = await directory.CreateLoadedEquipmentRepositoryAsync();
        var categoryRepository = directory.CreateCategoryRepository();
        await categoryRepository.LoadAsync(CancellationToken.None);

        var context = new BusinessTestContext(directory, equipmentRepository, categoryRepository);
        return context;
    }

    public static BusinessClock CreateClock(TimeProvider timeProvider)
    {
        var options = Options.Create(new BusinessOptions());
        var clock = new BusinessClock(timeProvider, options);
        return clock;
    }

    public async Task<Dictionary<Guid, string>> GetCategoryNamesAsync()
    {
        var categories = await CategoryRepository.GetAllAsync(CancellationToken.None);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);
        return categoryNames;
    }

    public void Dispose()
    {
        _directory.Dispose();
    }
}
