using Arcanic.Endpoints.ResultMapping;
using Arcanic.Endpoints.Responses;
using Arcanic.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints;

/// <summary>
/// Converts results to HTTP results by hand, for endpoints that return an <see cref="IResult"/> and still want the
/// registered response format, for example to return a file on success and a problem on failure.
/// </summary>
public static class ResultHttpExtensions
{
    /// <summary>
    /// Converts a result to an HTTP result: <see cref="IEndpointResponseFactory.NoContent"/> on success,
    /// <see cref="IEndpointResponseFactory.Problem"/> on failure.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="httpContext">The current HTTP context, for example <c>IEndpointContext.HttpContext</c>.</param>
    /// <returns>The HTTP result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>AddResultMapping</c> wasn't called.</exception>
    public static IResult ToHttpResult(this Arcanic.Result.Result result, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(httpContext);

        var factory = httpContext.RequestServices.GetRequiredService<IEndpointResponseFactory>();

        return result.IsSuccess
            ? factory.NoContent(httpContext)
            : factory.Problem(GetMapper(httpContext).ToProblem(result), httpContext);
    }

    /// <summary>
    /// Converts a result to an HTTP result: <see cref="IEndpointResponseFactory.Ok{TValue}"/> on success,
    /// <see cref="IEndpointResponseFactory.Problem"/> on failure.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="httpContext">The current HTTP context, for example <c>IEndpointContext.HttpContext</c>.</param>
    /// <returns>The HTTP result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>AddResultMapping</c> wasn't called.</exception>
    public static IResult ToHttpResult<TValue>(this Result<TValue> result, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.ToHttpResult(httpContext, static value => value);
    }

    /// <summary>
    /// Converts a result to an HTTP result, mapping its value on success: <see cref="IEndpointResponseFactory.Ok{TValue}"/>
    /// with the mapped value, or <see cref="IEndpointResponseFactory.Problem"/> on failure.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="httpContext">The current HTTP context, for example <c>IEndpointContext.HttpContext</c>.</param>
    /// <param name="map">Maps the value to the response.</param>
    /// <returns>The HTTP result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>AddResultMapping</c> wasn't called.</exception>
    public static IResult ToHttpResult<TValue, TResponse>(this Result<TValue> result, HttpContext httpContext, Func<TValue, TResponse> map)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(map);

        var factory = httpContext.RequestServices.GetRequiredService<IEndpointResponseFactory>();

        return result.IsSuccess
            ? factory.Ok(map(result.Value), httpContext)
            : factory.Problem(GetMapper(httpContext).ToProblem(result), httpContext);
    }

    private static ResultProblemMapper GetMapper(HttpContext httpContext) =>
        httpContext.RequestServices.GetService<ResultProblemMapper>() ?? throw new InvalidOperationException(
            "Result mapping is not registered. Call AddResultMapping() on the builder returned by AddArcanicEndpoints().");
}
