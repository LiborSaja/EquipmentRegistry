using EquipmentRegistry.DataAccess.Interfaces;
using EquipmentRegistry.DataAccess.Options;
using EquipmentRegistry.DataAccess.Repositories;
using EquipmentRegistry.DataAccess.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EquipmentRegistry.DataAccess;

/// <summary>
/// Registers the services of the DataAccess layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the storage options, the JSON file store, the repositories and their loading at startup.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration with the <c>Storage</c> section.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .PostConfigure<IHostEnvironment>(ResolveDataDirectory)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<JsonFileStore>();

        // Singletons: the in-memory data and the write lock must be shared by all requests.
        // The concrete types are registered too, because StorageInitializer calls their LoadAsync,
        // which is not part of the interfaces used by the Business layer.
        services.AddSingleton<JsonEquipmentRepository>();
        services.AddSingleton<IEquipmentRepository>(provider => provider.GetRequiredService<JsonEquipmentRepository>());
        services.AddSingleton<JsonCategoryRepository>();
        services.AddSingleton<ICategoryRepository>(provider => provider.GetRequiredService<JsonCategoryRepository>());

        services.AddHostedService<StorageInitializer>();

        return services;
    }

    // A relative path is resolved against the content root, so the data are found no matter
    // which folder the application is started from.
    private static void ResolveDataDirectory(StorageOptions options, IHostEnvironment environment)
    {
        // An empty value is left as it is, so that validation reports it.
        if (string.IsNullOrWhiteSpace(options.DataDirectory))
        {
            return;
        }

        options.DataDirectory = Path.GetFullPath(options.DataDirectory, environment.ContentRootPath);
    }
}
