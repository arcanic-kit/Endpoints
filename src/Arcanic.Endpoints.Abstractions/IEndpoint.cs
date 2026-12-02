namespace Arcanic.Endpoints;

/// <summary>
/// Marks a class as an endpoint and describes how it is mapped. Implement <see cref="IEndpoint{TRequest, TResponse}"/>
/// or <see cref="IEndpoint{TResponse}"/> rather than this interface directly.
/// </summary>
/// <remarks>
/// <see cref="Configure"/> is static: it runs once at startup, when the endpoint is mapped, without creating the endpoint
/// or resolving its dependencies. The endpoint itself is resolved from the request's services on every call.
/// </remarks>
public interface IEndpoint
{
    /// <summary>
    /// Describes the endpoint: its HTTP method and route, its group, its OpenAPI information and any other metadata.
    /// </summary>
    /// <param name="endpoint">The definition to fill, for example <c>endpoint.Post("{id}").InGroup&lt;OrdersGroup&gt;()</c>.</param>
    static abstract void Configure(IEndpointDefinition endpoint);
}
