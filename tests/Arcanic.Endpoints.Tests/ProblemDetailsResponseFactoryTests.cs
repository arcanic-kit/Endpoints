using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Arcanic.Endpoints.Tests;

public sealed class ProblemDetailsResponseFactoryTests
{
    private readonly ProblemDetailsEndpointResponseFactory _factory = new();
    private readonly DefaultHttpContext _httpContext = new();

    [Fact]
    public void Problem_ErrorsWithoutProperty_ReturnsProblemDetailsWithCodeAndErrors()
    {
        // Arrange
        var problem = new EndpointProblem(404, "NotFound")
        {
            Detail = "Order 7 was not found.",
            Code = "Order.NotFound",
            Errors = [new EndpointProblemError("Order.NotFound", "Order 7 was not found.")],
        };

        // Act
        var result = Assert.IsType<ProblemHttpResult>(_factory.Problem(problem, _httpContext));

        // Assert
        Assert.Equal(404, result.StatusCode);
        Assert.IsNotType<HttpValidationProblemDetails>(result.ProblemDetails);
        Assert.Equal("NotFound", result.ProblemDetails.Title);
        Assert.Equal("Order 7 was not found.", result.ProblemDetails.Detail);
        Assert.Equal("Order.NotFound", result.ProblemDetails.Extensions["code"]);
        Assert.Same(problem.Errors, result.ProblemDetails.Extensions["errors"]);
    }

    [Fact]
    public void Problem_ErrorsWithProperty_ReturnsValidationProblemGroupedByProperty()
    {
        // Arrange
        var problem = new EndpointProblem(400, "Validation failed.")
        {
            Errors =
            [
                new EndpointProblemError("NotEmpty", "Name is required.", "Name"),
                new EndpointProblemError("MaxLength", "Name is too long.", "Name"),
                new EndpointProblemError("GreaterThan", "Quantity must be positive.", "Quantity"),
            ],
        };

        // Act
        var result = Assert.IsType<ProblemHttpResult>(_factory.Problem(problem, _httpContext));

        // Assert
        var details = Assert.IsType<HttpValidationProblemDetails>(result.ProblemDetails);
        Assert.Equal(400, details.Status);
        Assert.Equal(["Name is required.", "Name is too long."], details.Errors["Name"]);
        Assert.Equal(["Quantity must be positive."], details.Errors["Quantity"]);
        Assert.False(details.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public void Describe_Defaults_UseJsonAndProblemContentTypes()
    {
        // Act
        var ok = _factory.DescribeOk(typeof(string));
        var noContent = _factory.DescribeNoContent();
        var problem = _factory.DescribeProblem(409);
        var validation = _factory.DescribeValidationProblem();

        // Assert
        Assert.Equal(new EndpointResponseDescription(200, typeof(string), "application/json"), ok);
        Assert.Equal(new EndpointResponseDescription(204), noContent);
        Assert.Equal(new EndpointResponseDescription(409, typeof(ProblemDetails), "application/problem+json"), problem);
        Assert.Equal(new EndpointResponseDescription(400, typeof(HttpValidationProblemDetails), "application/problem+json"), validation);
    }

    [Fact]
    public void OkAndNoContent_Defaults_ReturnTypedResults()
    {
        // Act
        var ok = _factory.Ok(42, _httpContext);
        var noContent = _factory.NoContent(_httpContext);

        // Assert
        Assert.Equal(42, Assert.IsType<Ok<int>>(ok).Value);
        Assert.IsType<NoContent>(noContent);
    }
}
