using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints;

/// <summary>
/// The default implementation of <see cref="IEndpointContext"/>. The library sets the HTTP context of each request
/// before it resolves the endpoint.
/// </summary>
/// <remarks>
/// In unit tests, create one from a <c>DefaultHttpContext</c>: <c>new EndpointContext(new DefaultHttpContext { User = user })</c>.
/// </remarks>
public sealed class EndpointContext : IEndpointContext
{
    private HttpContext? _httpContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="EndpointContext"/> class, without a current request.
    /// </summary>
    public EndpointContext()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="EndpointContext"/> class for a request.
    /// </summary>
    /// <param name="httpContext">The HTTP context of the request.</param>
    public EndpointContext(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        _httpContext = httpContext;
    }

    /// <inheritdoc />
    public HttpContext HttpContext
    {
        get => _httpContext ?? throw new InvalidOperationException(
            "There is no current request. IEndpointContext is only available while an endpoint handles a request.");
        internal set => _httpContext = value;
    }

    /// <inheritdoc />
    public ClaimsPrincipal User => HttpContext.User;
}
