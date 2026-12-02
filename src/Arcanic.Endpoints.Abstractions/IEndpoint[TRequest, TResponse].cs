namespace Arcanic.Endpoints;

/// <summary>
/// An endpoint that receives a request and returns a response: the Request, Endpoint, Response (REPR) pattern.
/// </summary>
/// <typeparam name="TRequest">
/// The request, bound from the HTTP request. By default it is read from the query string and route for <c>GET</c>,
/// <c>DELETE</c> and <c>HEAD</c>, and from the JSON body otherwise; see <see cref="RequestSource"/>.
/// </typeparam>
/// <typeparam name="TResponse">
/// The response. An <see cref="Microsoft.AspNetCore.Http.IResult"/> is written as is; any other value goes through the
/// registered response converters (for example the one for <c>Arcanic.Result</c>) or is returned with <c>200 OK</c>.
/// </typeparam>
/// <example>
/// <code>
/// public sealed class GetOrderEndpoint(IOrderStore store) : IEndpoint&lt;GetOrderRequest, OrderResponse&gt;
/// {
///     public static void Configure(IEndpointDefinition endpoint) =>
///         endpoint.Get("{id}").InGroup&lt;OrdersGroup&gt;().Summary("Get an order");
///
///     public async Task&lt;OrderResponse&gt; HandleAsync(GetOrderRequest request, CancellationToken cancellationToken) =>
///         await store.GetAsync(request.Id, cancellationToken);
/// }
/// </code>
/// </example>
public interface IEndpoint<in TRequest, TResponse> : IEndpoint
{
    /// <summary>
    /// Handles the request.
    /// </summary>
    /// <param name="request">The bound request.</param>
    /// <param name="cancellationToken">Signals that the client aborted the request.</param>
    /// <returns>The response.</returns>
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
