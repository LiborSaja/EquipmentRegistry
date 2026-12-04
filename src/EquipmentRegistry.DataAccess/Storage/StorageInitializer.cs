using EquipmentRegistry.DataAccess.Options;
using EquipmentRegistry.DataAccess.Repositories;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EquipmentRegistry.DataAccess.Storage;

/// <summary>
/// Loads the data files into the repositories when the application starts, before the first request
/// is served. A missing data directory is created.
/// </summary>
public class StorageInitializer(
    IOptions<StorageOptions> options,
    JsonEquipmentRepository equipmentRepository,
    JsonCategoryRepository categoryRepository,
    ILogger<StorageInitializer> logger) : IHostedService
{
    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var dataDirectory = options.Value.DataDirectory;
        logger.LogInformation("Using data directory {DataDirectory}.", dataDirectory);

        Directory.CreateDirectory(dataDirectory);

        await categoryRepository.LoadAsync(cancellationToken);
        await equipmentRepository.LoadAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
