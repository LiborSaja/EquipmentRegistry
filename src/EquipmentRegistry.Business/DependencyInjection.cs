using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Business.Managers;
using EquipmentRegistry.Business.Options;
using EquipmentRegistry.Business.Time;
using EquipmentRegistry.Business.Validation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EquipmentRegistry.Business;

/// <summary>
/// Registers the services of the Business layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the business options, the clock, the validator and the managers.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration with the <c>Business</c> section.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        // Validated at startup, so a wrong time zone stops the application immediately
        // instead of failing the first request that needs "today".
        services.AddOptions<BusinessOptions>()
            .Bind(configuration.GetSection(BusinessOptions.SectionName))
            .Validate(options => IsKnownTimeZone(options.TimeZone), "Business:TimeZone must be a known time zone id, e.g. Europe/Prague.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);

        // The clock holds no per-request state, so one instance is enough.
        services.AddSingleton<BusinessClock>();

        services.AddScoped<EquipmentValidator>();
        services.AddScoped<IEquipmentManager, EquipmentManager>();
        services.AddScoped<ICategoryManager, CategoryManager>();
        services.AddScoped<IEquipmentExportManager, EquipmentExportManager>();

        return services;
    }

    private static bool IsKnownTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return false;
        }

        // FindSystemTimeZoneById is the only way to check an id; it reports an unknown one by an exception.
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}
