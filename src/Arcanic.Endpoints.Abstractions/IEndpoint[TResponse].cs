namespace Arcanic.Endpoints;

/// <summary>
/// An endpoint that takes no request and returns a response.
/// </summary>
/// <typeparam name="TResponse">
/// The response. An <see cref="Microsoft.AspNetCore.Http.IResult"/> is written as is; any other value goes through the
/// registered response converters or is returned with <c>200 OK</c>.
/// </typeparam>
/// <remarks>
/// Use <see cref="IEndpointContext"/> to read the current user or the <see cref="Microsoft.AspNetCore.Http.HttpContext"/>.
/// </remarks>
public interface IEndpoint<TResponse> : IEndpoint
{
    /// <summary>
    /// Handles the request.
    /// </summary>
    /// <param name="cancellationToken">Signals that the client aborted the request.</param>
    /// <returns>The response.</returns>
    Task<TResponse> HandleAsync(CancellationToken cancellationToken);
}
