using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Tests;

public sealed class ResponseFactoryTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 14, 30, 0, DateTimeKind.Utc);

    private readonly DefaultEndpointResponseFactory _factory = new();
    private readonly DefaultHttpContext _httpContext = new()
    {
        RequestServices = new ServiceCollection().AddSingleton<TimeProvider>(new FixedTimeProvider(Now)).BuildServiceProvider(),
    };

    [Fact]
    public void Ok_Value_ReturnsOkEnvelopeWithTheData()
    {
        // Act
        var result = Assert.IsType<Ok<ApiResponse<int>>>(_factory.Ok(42, _httpContext));

        // Assert
        var response = Assert.IsType<ApiResponse<int>>(result.Value);
        Assert.True(response.IsSuccess);
        Assert.Equal("Request processed successfully.", response.Message);
        Assert.Equal(42, response.Data);
        Assert.Null(response.Errors);
        Assert.Equal(Now, response.Timestamp);
    }

    [Fact]
    public void NoContent_Default_ReturnsOkEnvelopeWithoutData()
    {
        // Act
        var result = Assert.IsType<Ok<ApiResponse<object>>>(_factory.NoContent(_httpContext));

        // Assert
        var response = Assert.IsType<ApiResponse<object>>(result.Value);
        Assert.True(response.IsSuccess);
        Assert.Equal("Request processed successfully.", response.Message);
        Assert.Null(response.Data);
    }

    [Fact]
    public void Problem_Errors_ReturnsFailureEnvelopeWithTheTitleAndEveryMessage()
    {
        // Arrange
        var problem = new EndpointProblem(404, "NotFound")
        {
            Detail = "Order 7 was not found.",
            Code = "Order.NotFound",
            Errors = [new EndpointProblemError("Order.NotFound", "Order 7 was not found.")],
        };

        // Act
        var result = Assert.IsType<JsonHttpResult<ApiResponse<object>>>(_factory.Problem(problem, _httpContext));

        // Assert
        Assert.Equal(404, result.StatusCode);
        var response = Assert.IsType<ApiResponse<object>>(result.Value);
        Assert.False(response.IsSuccess);
        Assert.Equal("NotFound", response.Message);
        Assert.Equal(["Order 7 was not found."], response.Errors!);
        Assert.Null(response.Data);
        Assert.Equal(Now, response.Timestamp);
    }

    [Fact]
    public void Problem_ValidationErrors_ListsEveryMessageInOrder()
    {
        // Arrange
        var problem = new EndpointProblem(400, "Validation failed.")
        {
            Errors =
            [
                new EndpointProblemError("NotEmpty", "Name is required.", "Name"),
                new EndpointProblemError("GreaterThan", "Quantity must be positive.", "Quantity"),
            ],
        };

        // Act
        var result = Assert.IsType<JsonHttpResult<ApiResponse<object>>>(_factory.Problem(problem, _httpContext));

        // Assert
        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Validation failed.", result.Value!.Message);
        Assert.Equal(["Name is required.", "Quantity must be positive."], result.Value.Errors!);
    }

    [Theory]
    [InlineData("Something failed.", new[] { "Something failed." })]
    [InlineData(null, new string[0])]
    public void Problem_WithoutErrors_ListsTheDetailWhenThereIsOne(string? detail, string[] expected)
    {
        // Arrange
        var problem = new EndpointProblem(500, "Failure") { Detail = detail };

        // Act
        var result = Assert.IsType<JsonHttpResult<ApiResponse<object>>>(_factory.Problem(problem, _httpContext));

        // Assert
        Assert.Equal(expected, result.Value!.Errors!);
    }

    [Fact]
    public void Ok_WithoutTimeProvider_UsesTheSystemClock()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var result = Assert.IsType<Ok<ApiResponse<int>>>(_factory.Ok(1, new DefaultHttpContext()));

        // Assert
        Assert.InRange(result.Value!.Timestamp, before, DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, result.Value.Timestamp.Kind);
    }

    [Fact]
    public void Ok_DerivedFactory_UsesItsSuccessMessage()
    {
        // Act
        var result = Assert.IsType<Ok<ApiResponse<int>>>(new DoneResponseFactory().Ok(1, _httpContext));

        // Assert
        Assert.Equal("Done.", result.Value!.Message);
    }

    [Fact]
    public void Describe_Defaults_DescribeJsonEnvelopes()
    {
        // Act
        var ok = _factory.DescribeOk(typeof(string));
        var noContent = _factory.DescribeNoContent();
        var problem = _factory.DescribeProblem(409);
        var validation = _factory.DescribeValidationProblem();

        // Assert
        Assert.Equal(new EndpointResponseDescription(200, typeof(ApiResponse<string>), "application/json"), ok);
        Assert.Equal(new EndpointResponseDescription(200, typeof(ApiResponse<object>), "application/json"), noContent);
        Assert.Equal(new EndpointResponseDescription(409, typeof(ApiResponse<object>), "application/json"), problem);
        Assert.Equal(new EndpointResponseDescription(400, typeof(ApiResponse<object>), "application/json"), validation);
    }

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }

    private sealed class DoneResponseFactory : DefaultEndpointResponseFactory
    {
        protected override string SuccessMessage => "Done.";
    }
}
