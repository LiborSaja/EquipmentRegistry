using EquipmentRegistry.Business;
using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Business.Options;
using EquipmentRegistry.Business.Time;
using EquipmentRegistry.DataAccess;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace EquipmentRegistry.UnitTests.Business;

public class DependencyInjectionTests
{
    [Fact]
    public void AddBusiness_NoTimeZoneConfigured_UsesPrague()
    {
        using var provider = BuildProvider(timeZone: null);

        var options = provider.GetRequiredService<IOptions<BusinessOptions>>().Value;

        Assert.Equal("Europe/Prague", options.TimeZone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Mars/Olympus")]
    public void AddBusiness_UnknownTimeZone_FailsValidation(string timeZone)
    {
        using var provider = BuildProvider(timeZone);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<BusinessOptions>>().Value);
    }

    [Fact]
    public void AddBusiness_Managers_AreResolvedPerScope()
    {
        using var provider = BuildProvider(timeZone: "Europe/Prague");
        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var first = firstScope.ServiceProvider.GetRequiredService<IEquipmentManager>();
        var second = secondScope.ServiceProvider.GetRequiredService<IEquipmentManager>();

        Assert.NotSame(first, second);
        Assert.Same(first, firstScope.ServiceProvider.GetRequiredService<IEquipmentManager>());
        Assert.NotNull(firstScope.ServiceProvider.GetRequiredService<ICategoryManager>());
        Assert.NotNull(firstScope.ServiceProvider.GetRequiredService<IEquipmentExportManager>());
        Assert.Same(provider.GetRequiredService<BusinessClock>(), provider.GetRequiredService<BusinessClock>());
    }

    private static ServiceProvider BuildProvider(string? timeZone)
    {
        var settings = new Dictionary<string, string?> { ["Storage:DataDirectory"] = Path.GetTempPath() };
        if (timeZone is not null)
        {
            settings["Business:TimeZone"] = timeZone;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { ContentRootPath = Path.GetTempPath() });
        services.AddDataAccess(configuration);
        services.AddBusiness(configuration);

        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        return provider;
    }
}
