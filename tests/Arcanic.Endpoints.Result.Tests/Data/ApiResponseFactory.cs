using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Result.Tests.Data;

/// <summary>
/// An envelope used by an existing API for every response, successful or not.
/// </summary>
public sealed class ApiResponse<TData>
{
    public bool IsSuccess { get; set; }

    public string Message { get; set; } = string.Empty;

    public TData? Data { get; set; }

    public List<string>? Errors { get; set; }
}

/// <summary>
/// Keeps that API's contract: <c>200</c> with an envelope on success (also without data), and the error type's status with
/// an envelope whose message is the problem title on failure.
/// </summary>
public sealed class ApiResponseFactory : IEndpointResponseFactory
{
    public IResult Ok<TValue>(TValue value, HttpContext httpContext) =>
        TypedResults.Ok(new ApiResponse<TValue> { IsSuccess = true, Message = "Request processed successfully.", Data = value });

    public IResult NoContent(HttpContext httpContext) =>
        TypedResults.Ok(new ApiResponse<object?> { IsSuccess = true, Message = "Request processed successfully." });

    public IResult Problem(EndpointProblem problem, HttpContext httpContext) =>
        TypedResults.Json(
            new ApiResponse<object?> { IsSuccess = false, Message = problem.Title, Errors = problem.Errors.Select(static error => error.Message).ToList() },
            statusCode: problem.StatusCode);

    public EndpointResponseDescription DescribeOk(Type valueType) =>
        new(StatusCodes.Status200OK, typeof(ApiResponse<>).MakeGenericType(valueType), "application/json");

    public EndpointResponseDescription DescribeNoContent() =>
        new(StatusCodes.Status200OK, typeof(ApiResponse<object>), "application/json");

    public EndpointResponseDescription DescribeProblem(int statusCode) =>
        new(statusCode, typeof(ApiResponse<object>), "application/json");

    public EndpointResponseDescription DescribeValidationProblem() =>
        new(StatusCodes.Status400BadRequest, typeof(ApiResponse<object>), "application/json");
}
