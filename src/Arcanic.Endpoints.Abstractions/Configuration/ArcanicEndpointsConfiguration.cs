using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Configuration;

/// <summary>
/// Configures how endpoints are registered in the dependency injection container.
/// </summary>
public class ArcanicEndpointsConfiguration
{
    /// <summary>
    /// Gets or sets the lifetime of the registered endpoints. Defaults to <see cref="ServiceLifetime.Scoped"/>.
    /// </summary>
    /// <remarks>
    /// Endpoints are resolved once per request, so <see cref="ServiceLifetime.Scoped"/> and <see cref="ServiceLifetime.Transient"/>
    /// behave the same. A <see cref="ServiceLifetime.Singleton"/> endpoint must not depend on scoped services,
    /// <see cref="IEndpointContext"/> included.
    /// </remarks>
    public ServiceLifetime EndpointLifetime { get; set; } = ServiceLifetime.Scoped;

    /// <summary>
    /// Gets or sets a value indicating whether assembly scanning also registers internal endpoint classes. Defaults to <see langword="false"/>.
    /// </summary>
    public bool IncludeInternalTypes { get; set; }

    /// <summary>
    /// Checks that the configuration is valid.
    /// </summary>
    /// <exception cref="InvalidOperationException">The configuration is not valid.</exception>
    public void Validate()
    {
        if (!Enum.IsDefined(EndpointLifetime))
        {
            throw new InvalidOperationException($"'{EndpointLifetime}' is not a valid endpoint lifetime.");
        }
    }
}
