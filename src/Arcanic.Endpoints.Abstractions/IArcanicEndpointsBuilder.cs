using Arcanic.Endpoints.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints;

/// <summary>
/// Registers endpoints and extensions in the dependency injection container. Returned by <c>AddArcanicEndpoints</c>.
/// </summary>
public interface IArcanicEndpointsBuilder
{
    /// <summary>
    /// Gets the service collection the endpoints are registered in.
    /// </summary>
    IServiceCollection Services { get; }

    /// <summary>
    /// Gets the registration configuration.
    /// </summary>
    ArcanicEndpointsConfiguration Configuration { get; }
}
