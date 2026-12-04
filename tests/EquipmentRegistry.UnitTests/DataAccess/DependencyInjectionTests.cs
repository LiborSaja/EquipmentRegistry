using EquipmentRegistry.DataAccess;
using EquipmentRegistry.DataAccess.Interfaces;
using EquipmentRegistry.DataAccess.Options;
using EquipmentRegistry.DataAccess.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace EquipmentRegistry.UnitTests.DataAccess;

public class DependencyInjectionTests
{
    private static readonly string ContentRoot = Path.Combine(Path.GetTempPath(), "EquipmentRegistryContentRoot");

    [Fact]
    public void AddDataAccess_RelativeDirectory_IsResolvedAgainstContentRoot()
    {
        using var provider = BuildProvider("data");

        var options = provider.GetRequiredService<IOptions<StorageOptions>>().Value;

        Assert.Equal(Path.Combine(ContentRoot, "data"), options.DataDirectory);
    }

    [Fact]
    public void AddDataAccess_AbsoluteDirectory_IsKept()
    {
        var absolutePath = Path.Combine(Path.GetTempPath(), "EquipmentRegistryData");
        using var provider = BuildProvider(absolutePath);

        var options = provider.GetRequiredService<IOptions<StorageOptions>>().Value;

        Assert.Equal(absolutePath, options.DataDirectory);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddDataAccess_EmptyDirectory_FailsValidation(string dataDirectory)
    {
        using var provider = BuildProvider(dataDirectory);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StorageOptions>>().Value);
    }

    [Fact]
    public void AddDataAccess_Repositories_AreSingletonsSharedWithConcreteTypes()
    {
        using var provider = BuildProvider("data");

        var equipmentRepository = provider.GetRequiredService<IEquipmentRepository>();
        var categoryRepository = provider.GetRequiredService<ICategoryRepository>();

        Assert.Same(provider.GetRequiredService<JsonEquipmentRepository>(), equipmentRepository);
        Assert.Same(provider.GetRequiredService<JsonCategoryRepository>(), categoryRepository);
    }

    private static ServiceProvider BuildProvider(string dataDirectory)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:DataDirectory"] = dataDirectory })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { ContentRootPath = ContentRoot });
        services.AddDataAccess(configuration);

        var provider = services.BuildServiceProvider();
        return provider;
    }
}
