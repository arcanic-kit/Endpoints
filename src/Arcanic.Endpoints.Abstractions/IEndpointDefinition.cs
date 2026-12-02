using Microsoft.AspNetCore.Builder;

namespace Arcanic.Endpoints;

/// <summary>
/// Describes an endpoint, in its static <see cref="IEndpoint.Configure"/> method. Every method returns the definition,
/// so calls can be chained.
/// </summary>
public interface IEndpointDefinition
{
    /// <summary>
    /// Maps the endpoint to <c>GET</c> requests.
    /// </summary>
    /// <param name="pattern">The route pattern, relative to the group's prefix. Empty maps the group's prefix itself.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Get(string pattern = "");

    /// <summary>
    /// Maps the endpoint to <c>POST</c> requests.
    /// </summary>
    /// <param name="pattern">The route pattern, relative to the group's prefix. Empty maps the group's prefix itself.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Post(string pattern = "");

    /// <summary>
    /// Maps the endpoint to <c>PUT</c> requests.
    /// </summary>
    /// <param name="pattern">The route pattern, relative to the group's prefix. Empty maps the group's prefix itself.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Put(string pattern = "");

    /// <summary>
    /// Maps the endpoint to <c>PATCH</c> requests.
    /// </summary>
    /// <param name="pattern">The route pattern, relative to the group's prefix. Empty maps the group's prefix itself.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Patch(string pattern = "");

    /// <summary>
    /// Maps the endpoint to <c>DELETE</c> requests.
    /// </summary>
    /// <param name="pattern">The route pattern, relative to the group's prefix. Empty maps the group's prefix itself.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Delete(string pattern = "");

    /// <summary>
    /// Maps the endpoint to one or more HTTP methods.
    /// </summary>
    /// <param name="pattern">The route pattern, relative to the group's prefix.</param>
    /// <param name="httpMethods">The HTTP methods, for example <c>"GET", "HEAD"</c>.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Methods(string pattern, params string[] httpMethods);

    /// <summary>
    /// Puts the endpoint in a group: the group's prefix comes before the endpoint's pattern, and the group's
    /// tags, authorization and filters apply to the endpoint.
    /// </summary>
    /// <typeparam name="TGroup">The group.</typeparam>
    /// <returns>This definition.</returns>
    IEndpointDefinition InGroup<TGroup>()
        where TGroup : IEndpointGroup;

    /// <summary>
    /// Chooses where the request is read from, instead of the inferred source.
    /// </summary>
    /// <param name="source">The request source.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition BindFrom(RequestSource source);

    /// <summary>
    /// Names the endpoint, for link generation and as the OpenAPI operation id.
    /// </summary>
    /// <param name="name">The endpoint name, unique in the application.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Name(string name);

    /// <summary>
    /// Sets the OpenAPI summary.
    /// </summary>
    /// <param name="summary">A short summary.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Summary(string summary);

    /// <summary>
    /// Sets the OpenAPI description.
    /// </summary>
    /// <param name="description">A longer description.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Description(string description);

    /// <summary>
    /// Adds OpenAPI tags, in addition to the group's.
    /// </summary>
    /// <param name="tags">The tags.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Tags(params string[] tags);

    /// <summary>
    /// Allows anonymous access, overriding the group's or the application's authorization.
    /// </summary>
    /// <returns>This definition.</returns>
    IEndpointDefinition AllowAnonymous();

    /// <summary>
    /// Requires authorization: an authenticated user, or the given policies.
    /// </summary>
    /// <param name="policyNames">The policies; none requires the default policy.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition RequireAuthorization(params string[] policyNames);

    /// <summary>
    /// Documents problem responses the endpoint can return, in the format of the registered response factory.
    /// </summary>
    /// <param name="statusCodes">The status codes, for example <c>404</c> and <c>409</c>.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition ProducesProblem(params int[] statusCodes);

    /// <summary>
    /// Maps the endpoint only when a condition holds at startup, for example when an optional service is registered.
    /// </summary>
    /// <param name="predicate">Receives the application's services and returns whether to map the endpoint.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition MapWhen(Func<IServiceProvider, bool> predicate);

    /// <summary>
    /// Configures the endpoint directly on its <see cref="RouteHandlerBuilder"/>, for any metadata this definition
    /// doesn't cover: filters, rate limiting, caching, <c>DisableAntiforgery</c>, <c>WithMetadata</c>, ...
    /// </summary>
    /// <param name="configure">Configures the route handler. Runs after the definition and the conventions.</param>
    /// <returns>This definition.</returns>
    IEndpointDefinition Configure(Action<RouteHandlerBuilder> configure);
}
