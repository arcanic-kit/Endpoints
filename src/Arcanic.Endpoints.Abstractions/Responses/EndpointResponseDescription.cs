namespace Arcanic.Endpoints.Responses;

/// <summary>
/// Describes one response of an endpoint for the OpenAPI document.
/// </summary>
/// <param name="StatusCode">The HTTP status code.</param>
/// <param name="Type">The type of the response body, or <see langword="null"/> when there is none.</param>
/// <param name="ContentType">The content type of the response body, or <see langword="null"/> when there is none.</param>
public sealed record EndpointResponseDescription(int StatusCode, Type? Type = null, string? ContentType = null);
