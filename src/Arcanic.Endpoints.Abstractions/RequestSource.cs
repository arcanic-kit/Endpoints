namespace Arcanic.Endpoints;

/// <summary>
/// Where the request of an endpoint is read from.
/// </summary>
/// <remarks>
/// When an endpoint doesn't choose with <see cref="IEndpointDefinition.BindFrom"/>, the source is inferred:
/// <list type="bullet">
/// <item><description><see cref="Parameters"/> for <c>GET</c>, <c>DELETE</c>, <c>HEAD</c> and <c>OPTIONS</c>, or when the request
/// marks a member with a binding attribute such as <c>[FromRoute]</c>, <c>[FromQuery]</c> or <c>[FromBody]</c>;</description></item>
/// <item><description><see cref="Form"/> when the request has an <c>IFormFile</c> or <c>IFormFileCollection</c> member;</description></item>
/// <item><description><see cref="Body"/> otherwise.</description></item>
/// </list>
/// </remarks>
public enum RequestSource
{
    /// <summary>
    /// The whole request is the JSON body, like a <c>[FromBody]</c> parameter.
    /// </summary>
    Body = 0,

    /// <summary>
    /// Each member of the request is bound on its own, like an <c>[AsParameters]</c> parameter: from the route or the
    /// query string by default, or from where its attribute says. Use it to combine route values and a body:
    /// <c>record UpdateOrderRequest([FromRoute] Guid Id, [FromBody] UpdateOrderBody Body)</c>.
    /// </summary>
    Parameters = 1,

    /// <summary>
    /// The request is read from a form, like a <c>[FromForm]</c> parameter. Use it for file uploads.
    /// Form endpoints need antiforgery validation, unless they call <c>DisableAntiforgery()</c>.
    /// </summary>
    Form = 2,
}
