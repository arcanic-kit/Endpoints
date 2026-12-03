using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Responses;

/// <summary>
/// Builds every HTTP response the library writes: successes, empty successes and problems. Replace it to change the
/// response format of the whole API.
/// </summary>
/// <remarks>
/// The default implementation, <c>DefaultEndpointResponseFactory</c>, writes every response in an
/// <see cref="ApiResponse{TData}"/> envelope, with <c>200 OK</c> for every success. <c>ProblemDetailsEndpointResponseFactory</c>
/// writes the value as is, <c>204 No Content</c> for empty successes and RFC 9457 problem details for failures. Register
/// another one with <c>UseResponseFactory&lt;TFactory&gt;()</c>. The <c>Describe…</c> methods keep the OpenAPI document in step with the
/// responses: they are called once per endpoint at startup.
/// </remarks>
public interface IEndpointResponseFactory
{
    /// <summary>
    /// Builds a successful response that carries a value.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="httpContext">The current HTTP context.</param>
    /// <returns>The HTTP result.</returns>
    IResult Ok<TValue>(TValue value, HttpContext httpContext);

    /// <summary>
    /// Builds a successful response without a value.
    /// </summary>
    /// <param name="httpContext">The current HTTP context.</param>
    /// <returns>The HTTP result.</returns>
    IResult NoContent(HttpContext httpContext);

    /// <summary>
    /// Builds a failed response.
    /// </summary>
    /// <param name="problem">The problem to report.</param>
    /// <param name="httpContext">The current HTTP context.</param>
    /// <returns>The HTTP result.</returns>
    IResult Problem(EndpointProblem problem, HttpContext httpContext);

    /// <summary>
    /// Describes, for OpenAPI, the response <see cref="Ok{TValue}"/> writes for a value type.
    /// </summary>
    /// <param name="valueType">The value type.</param>
    /// <returns>The response description.</returns>
    EndpointResponseDescription DescribeOk(Type valueType);

    /// <summary>
    /// Describes, for OpenAPI, the response <see cref="NoContent"/> writes.
    /// </summary>
    /// <returns>The response description.</returns>
    EndpointResponseDescription DescribeNoContent();

    /// <summary>
    /// Describes, for OpenAPI, the response <see cref="Problem"/> writes for a status code.
    /// </summary>
    /// <param name="statusCode">The status code.</param>
    /// <returns>The response description.</returns>
    EndpointResponseDescription DescribeProblem(int statusCode);

    /// <summary>
    /// Describes, for OpenAPI, the response <see cref="Problem"/> writes for a request that failed validation
    /// (a problem whose errors name the invalid properties).
    /// </summary>
    /// <returns>The response description.</returns>
    EndpointResponseDescription DescribeValidationProblem();
}
