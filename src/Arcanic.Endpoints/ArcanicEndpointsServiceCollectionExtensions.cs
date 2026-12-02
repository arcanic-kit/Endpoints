using Arcanic.Endpoints.Configuration;
using Arcanic.Endpoints.Internal;
using Arcanic.Endpoints.Responses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arcanic.Endpoints;

/// <summary>
/// Provides extension methods for <see cref="IServiceCollection"/> to register Arcanic Endpoints services.
/// </summary>
public static class ArcanicEndpointsServiceCollectionExtensions
{
    /// <summary>
    /// Starts registering endpoints with the default configuration (scoped endpoints, public classes only).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>A builder to register endpoints, for example with <c>AddEndpoints</c>.</returns>
    public static DefaultArcanicEndpointsBuilder AddArcanicEndpoints(this IServiceCollection services) =>
        services.AddArcanicEndpoints(new ArcanicEndpointsConfiguration());

    /// <summary>
    /// Starts registering endpoints with a custom configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Configures the registration.</param>
    /// <returns>A builder to register endpoints.</returns>
    public static DefaultArcanicEndpointsBuilder AddArcanicEndpoints(this IServiceCollection services, Action<ArcanicEndpointsConfiguration> configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var serviceConfig = new ArcanicEndpointsConfiguration();
        configuration.Invoke(serviceConfig);

        return services.AddArcanicEndpoints(serviceConfig);
    }

    /// <summary>
    /// Starts registering endpoints with the specified configuration instance.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The registration configuration.</param>
    /// <returns>A builder to register endpoints.</returns>
    public static DefaultArcanicEndpointsBuilder AddArcanicEndpoints(this IServiceCollection services, ArcanicEndpointsConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        var builder = new DefaultArcanicEndpointsBuilder(services, configuration);

        EndpointCatalog.GetOrAdd(services);
        services.TryAddSingleton<IEndpointResponseFactory, DefaultEndpointResponseFactory>();
        services.TryAddScoped<EndpointContext>();
        services.TryAddScoped<IEndpointContext>(static provider => provider.GetRequiredService<EndpointContext>());

        return builder;
    }
}
