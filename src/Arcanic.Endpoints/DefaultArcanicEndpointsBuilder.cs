using Arcanic.Endpoints.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints;

/// <summary>
/// The default implementation of <see cref="IArcanicEndpointsBuilder"/>.
/// </summary>
public class DefaultArcanicEndpointsBuilder : IArcanicEndpointsBuilder
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultArcanicEndpointsBuilder"/> class.
    /// </summary>
    /// <param name="services">The service collection to register endpoints in.</param>
    /// <param name="configuration">The registration configuration.</param>
    /// <exception cref="InvalidOperationException"><paramref name="configuration"/> is not valid.</exception>
    public DefaultArcanicEndpointsBuilder(IServiceCollection services, ArcanicEndpointsConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        configuration.Validate();

        Services = services;
        Configuration = configuration;
    }

    /// <inheritdoc />
    public IServiceCollection Services { get; }

    /// <inheritdoc />
    public ArcanicEndpointsConfiguration Configuration { get; }
}
