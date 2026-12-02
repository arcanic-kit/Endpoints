namespace Arcanic.Endpoints.Conventions;

/// <summary>
/// Describes an endpoint being mapped, for <see cref="IEndpointConvention"/>.
/// </summary>
/// <param name="EndpointType">The endpoint class.</param>
/// <param name="RequestType">The request type, or <see langword="null"/> for an endpoint without a request.</param>
/// <param name="ResponseType">The response type.</param>
/// <param name="RequestSource">Where the request is read from, or <see langword="null"/> for an endpoint without a request.</param>
/// <param name="Pattern">The route pattern, relative to the endpoint's group.</param>
/// <param name="HttpMethods">The HTTP methods.</param>
/// <param name="GroupType">The endpoint's group, or <see langword="null"/> when it has none.</param>
public sealed record EndpointDescriptor(
    Type EndpointType,
    Type? RequestType,
    Type ResponseType,
    RequestSource? RequestSource,
    string Pattern,
    IReadOnlyList<string> HttpMethods,
    Type? GroupType);
