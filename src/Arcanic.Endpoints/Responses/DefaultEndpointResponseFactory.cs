using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Responses;

/// <summary>
/// The default response format: every response, successful or not, in an <see cref="ApiResponse{TData}"/> envelope.
/// </summary>
/// <remarks>
/// <para>
/// A success is <c>200 OK</c> with its value in <c>data</c> and <see cref="SuccessMessage"/>; a success without a value is
/// <c>200 OK</c> too, with no data, so a client always gets a body to read. A failure has the problem's status code, its
/// title as the message (for a failed <c>Result</c>, the error type, such as <c>NotFound</c>; for a request that failed
/// validation, <c>Validation failed.</c>) and its error messages in <c>errors</c>, or its detail when it lists none.
/// </para>
/// <para>
/// The timestamp comes from the <see cref="TimeProvider"/> registered in the application, or the system clock.
/// Derive from this class to change part of the format, or register <see cref="ProblemDetailsEndpointResponseFactory"/>
/// for RFC 9457 problem details without an envelope.
/// </para>
/// </remarks>
public class DefaultEndpointResponseFactory : IEndpointResponseFactory
{
    /// <summary>
    /// The default <see cref="SuccessMessage"/>: <c>Request processed successfully.</c>
    /// </summary>
    public const string DefaultSuccessMessage = "Request processed successfully.";

    private const string JsonContentType = "application/json";

    /// <summary>
    /// Gets the message of every successful response. Defaults to <see cref="DefaultSuccessMessage"/>.
    /// </summary>
    protected virtual string SuccessMessage => DefaultSuccessMessage;

    /// <inheritdoc />
    public virtual IResult Ok<TValue>(TValue value, HttpContext httpContext) =>
        TypedResults.Ok(ApiResponse<TValue>.Success(value, SuccessMessage, GetTimestamp(httpContext)));

    /// <inheritdoc />
    public virtual IResult NoContent(HttpContext httpContext) =>
        TypedResults.Ok(ApiResponse<object>.Success(null, SuccessMessage, GetTimestamp(httpContext)));

    /// <inheritdoc />
    // Responses are written only by mapped endpoints, and MapArcanicEndpoints requires dynamic and unreferenced code.
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Runs only from endpoints mapped by MapArcanicEndpoints, annotated with RequiresUnreferencedCode.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Runs only from endpoints mapped by MapArcanicEndpoints, annotated with RequiresDynamicCode.")]
    public virtual IResult Problem(EndpointProblem problem, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(problem);

        var response = ApiResponse<object>.Failure(problem.Title, GetErrorMessages(problem), GetTimestamp(httpContext));
        return TypedResults.Json(response, statusCode: problem.StatusCode);
    }

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeOk(Type valueType)
    {
        ArgumentNullException.ThrowIfNull(valueType);

        return Envelope(StatusCodes.Status200OK, valueType);
    }

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeNoContent() =>
        Envelope(StatusCodes.Status200OK, typeof(object));

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeProblem(int statusCode) =>
        Envelope(statusCode, typeof(object));

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeValidationProblem() =>
        Envelope(StatusCodes.Status400BadRequest, typeof(object));

    /// <summary>
    /// Gets the time a response is written at, in UTC.
    /// </summary>
    /// <param name="httpContext">The current HTTP context.</param>
    /// <returns>The current time of the application's <see cref="TimeProvider"/>, or of the system clock.</returns>
    protected virtual DateTime GetTimestamp(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        var timeProvider = httpContext.RequestServices?.GetService<TimeProvider>() ?? TimeProvider.System;
        return timeProvider.GetUtcNow().UtcDateTime;
    }

    private static string[] GetErrorMessages(EndpointProblem problem)
    {
        if (problem.Errors.Count > 0)
        {
            return problem.Errors.Select(static error => error.Message).ToArray();
        }

        return string.IsNullOrEmpty(problem.Detail) ? [] : [problem.Detail];
    }

    // Describe… methods are called only by MapArcanicEndpoints.
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Runs only from MapArcanicEndpoints, annotated with RequiresDynamicCode.")]
    private static EndpointResponseDescription Envelope(int statusCode, Type dataType) =>
        new(statusCode, typeof(ApiResponse<>).MakeGenericType(dataType), JsonContentType);
}
