using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Responses;

/// <summary>
/// Turns the responses of a family of types into HTTP results, for example <c>Result</c> and <c>Result&lt;T&gt;</c>.
/// Converters are registered as singletons; the first one that accepts an endpoint's response type is used.
/// </summary>
/// <remarks>
/// Responses that no converter accepts are written as is when they are an <see cref="IResult"/>, and with
/// <see cref="IEndpointResponseFactory.Ok{TValue}"/> otherwise. A converter usually builds its results with the
/// registered <see cref="IEndpointResponseFactory"/>, so the response format stays the same across the API.
/// </remarks>
public interface IEndpointResponseConverter
{
    /// <summary>
    /// Gets a value indicating whether this converter handles a response type.
    /// </summary>
    /// <param name="responseType">The response type of an endpoint.</param>
    /// <returns><see langword="true"/> when the converter handles the type.</returns>
    bool CanConvert(Type responseType);

    /// <summary>
    /// Creates the function that converts responses of a type. Called once per endpoint, at startup.
    /// </summary>
    /// <typeparam name="TResponse">The response type; <see cref="CanConvert"/> returned <see langword="true"/> for it.</typeparam>
    /// <returns>A function that converts a response into an HTTP result.</returns>
    Func<TResponse, HttpContext, IResult> CreateConverter<TResponse>();

    /// <summary>
    /// Describes, for OpenAPI, the responses produced for a response type. Called once per endpoint, at startup.
    /// </summary>
    /// <param name="responseType">The response type; <see cref="CanConvert"/> returned <see langword="true"/> for it.</param>
    /// <returns>The response descriptions.</returns>
    IEnumerable<EndpointResponseDescription> Describe(Type responseType);
}
