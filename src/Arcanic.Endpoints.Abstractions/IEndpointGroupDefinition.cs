using Microsoft.AspNetCore.Routing;

namespace Arcanic.Endpoints;

/// <summary>
/// Describes an endpoint group, in its static <see cref="IEndpointGroup.Configure"/> method. Every method returns the
/// definition, so calls can be chained.
/// </summary>
public interface IEndpointGroupDefinition
{
    /// <summary>
    /// Sets the route prefix of the group, appended to the parent group's prefix.
    /// </summary>
    /// <param name="prefix">The prefix, for example <c>"v1"</c> or <c>"orders/{orderId}/lines"</c>.</param>
    /// <returns>This definition.</returns>
    IEndpointGroupDefinition Prefix(string prefix);

    /// <summary>
    /// Adds OpenAPI tags to every endpoint of the group.
    /// </summary>
    /// <param name="tags">The tags.</param>
    /// <returns>This definition.</returns>
    IEndpointGroupDefinition Tags(params string[] tags);

    /// <summary>
    /// Allows anonymous access to every endpoint of the group.
    /// </summary>
    /// <returns>This definition.</returns>
    IEndpointGroupDefinition AllowAnonymous();

    /// <summary>
    /// Requires authorization on every endpoint of the group: an authenticated user, or the given policies.
    /// </summary>
    /// <param name="policyNames">The policies; none requires the default policy.</param>
    /// <returns>This definition.</returns>
    IEndpointGroupDefinition RequireAuthorization(params string[] policyNames);

    /// <summary>
    /// Configures the group directly on its <see cref="RouteGroupBuilder"/>: filters, rate limiting, caching, ...
    /// </summary>
    /// <param name="configure">Configures the route group.</param>
    /// <returns>This definition.</returns>
    IEndpointGroupDefinition Configure(Action<RouteGroupBuilder> configure);
}
