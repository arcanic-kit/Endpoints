using Arcanic.Endpoints.Internal;
using Microsoft.AspNetCore.Routing;

namespace Arcanic.Endpoints;

/// <summary>
/// Provides extension methods for <see cref="IEndpointRouteBuilder"/> to map the registered endpoints.
/// </summary>
public static class ArcanicEndpointsRouteBuilderExtensions
{
    /// <summary>
    /// Maps every endpoint registered with <c>AddArcanicEndpoints().AddEndpoints(...)</c>, with its groups.
    /// </summary>
    /// <param name="endpoints">The route builder, usually the <c>WebApplication</c>. Pass a route group to put every
    /// endpoint under a common prefix, for example <c>app.MapGroup("api").MapArcanicEndpoints()</c>.</param>
    /// <returns>The route builder.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the library isn't registered, or when an endpoint or a group
    /// is not configured correctly.</exception>
    public static IEndpointRouteBuilder MapArcanicEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        EndpointMapper.MapAll(endpoints);
        return endpoints;
    }
}
