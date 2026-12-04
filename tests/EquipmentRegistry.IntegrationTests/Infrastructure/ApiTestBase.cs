namespace EquipmentRegistry.IntegrationTests.Infrastructure;

// Every test gets its own running API over its own temp copy of a data set (xUnit creates a new
// instance of the test class for every test), so tests that change data cannot affect each other.
public abstract class ApiTestBase : IDisposable
{
    public static readonly string BaseDataSetPath = Path.Combine(AppContext.BaseDirectory, "TestData", "BaseData");
    public static readonly string LargeDataSetPath = Path.Combine(AppContext.BaseDirectory, "TestData", "LargeData");

    protected ApiTestBase(string dataSetPath)
    {
        DataDirectory = Path.Combine(Path.GetTempPath(), "EquipmentRegistryIntegrationTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DataDirectory);
        foreach (var file in Directory.GetFiles(dataSetPath, "*.json"))
        {
            File.Copy(file, Path.Combine(DataDirectory, Path.GetFileName(file)));
        }

        Factory = new EquipmentApiFactory(DataDirectory);
        Client = Factory.CreateClient();
    }

    protected string DataDirectory { get; }

    protected EquipmentApiFactory Factory { get; }

    protected HttpClient Client { get; }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        Directory.Delete(DataDirectory, recursive: true);
        GC.SuppressFinalize(this);
    }
}
