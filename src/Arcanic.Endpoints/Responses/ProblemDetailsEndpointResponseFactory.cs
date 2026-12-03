using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Arcanic.Endpoints.Responses;

/// <summary>
/// A response format without an envelope: the value as is with <c>200 OK</c>, <c>204 No Content</c> for empty successes,
/// and RFC 9457 problem details for failures. Use it instead of the default <see cref="ApiResponse{TData}"/> envelope with
/// <c>UseResponseFactory&lt;ProblemDetailsEndpointResponseFactory&gt;()</c>.
/// </summary>
/// <remarks>
/// <para>
/// A problem whose errors name a property is written as a validation problem: its <c>errors</c> member maps each property
/// to its messages. Any other problem lists its errors, with their code and message, in an <c>errors</c> extension.
/// The problem's code, when it has one, is in a <c>code</c> extension.
/// </para>
/// <para>
/// Problems are written through <c>IProblemDetailsService</c> when the application registers it (<c>AddProblemDetails</c>),
/// so its customizations apply. Derive from this class to change part of the format.
/// </para>
/// </remarks>
public class ProblemDetailsEndpointResponseFactory : IEndpointResponseFactory
{
    private const string JsonContentType = "application/json";
    private const string ProblemContentType = "application/problem+json";

    /// <inheritdoc />
    public virtual IResult Ok<TValue>(TValue value, HttpContext httpContext) => TypedResults.Ok(value);

    /// <inheritdoc />
    public virtual IResult NoContent(HttpContext httpContext) => TypedResults.NoContent();

    /// <inheritdoc />
    public virtual IResult Problem(EndpointProblem problem, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(problem);

        var details = CreateProblemDetails(problem);
        return TypedResults.Problem(details);
    }

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeOk(Type valueType) =>
        new(StatusCodes.Status200OK, valueType, JsonContentType);

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeNoContent() =>
        new(StatusCodes.Status204NoContent);

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeProblem(int statusCode) =>
        new(statusCode, typeof(ProblemDetails), ProblemContentType);

    /// <inheritdoc />
    public virtual EndpointResponseDescription DescribeValidationProblem() =>
        new(StatusCodes.Status400BadRequest, typeof(HttpValidationProblemDetails), ProblemContentType);

    /// <summary>
    /// Creates the problem details written for a problem.
    /// </summary>
    /// <param name="problem">The problem.</param>
    /// <returns>A <see cref="HttpValidationProblemDetails"/> when an error names a property, a <see cref="ProblemDetails"/> otherwise.</returns>
    protected virtual ProblemDetails CreateProblemDetails(EndpointProblem problem)
    {
        ArgumentNullException.ThrowIfNull(problem);

        var isValidation = problem.Errors.Any(static error => error.Property is not null);

        ProblemDetails details = isValidation
            ? new HttpValidationProblemDetails(GroupByProperty(problem.Errors))
            : new ProblemDetails();

        details.Status = problem.StatusCode;
        details.Title = problem.Title;
        details.Detail = problem.Detail;

        if (problem.Code is not null)
        {
            details.Extensions["code"] = problem.Code;
        }

        if (!isValidation && problem.Errors.Count > 0)
        {
            details.Extensions["errors"] = problem.Errors;
        }

        return details;
    }

    private static Dictionary<string, string[]> GroupByProperty(IReadOnlyList<EndpointProblemError> errors) =>
        errors
            .GroupBy(static error => error.Property ?? string.Empty, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Select(static error => error.Message).ToArray(), StringComparer.Ordinal);
}
