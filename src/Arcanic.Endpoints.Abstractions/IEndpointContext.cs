using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints;

/// <summary>
/// Gives an endpoint access to the current HTTP request. Inject it in the endpoint's constructor.
/// </summary>
/// <remarks>
/// It is a scoped service, set before the endpoint is resolved. In unit tests, create an <c>EndpointContext</c> from a
/// <c>DefaultHttpContext</c> or substitute this interface.
/// </remarks>
public interface IEndpointContext
{
    /// <summary>
    /// Gets the current HTTP context.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when there is no current request.</exception>
    HttpContext HttpContext { get; }

    /// <summary>
    /// Gets the user of the current request.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when there is no current request.</exception>
    ClaimsPrincipal User { get; }
}
