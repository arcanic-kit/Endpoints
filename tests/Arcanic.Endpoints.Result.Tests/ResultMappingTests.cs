using System.Net;
using Arcanic.Endpoints.Responses;
using Arcanic.Endpoints.Result.Tests.Data;
using Arcanic.Endpoints.TestSupport;
using Arcanic.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Result.Tests;

public sealed class ResultMappingTests
{
    private static Task<EndpointTestHost> StartAsync(Action<ArcanicEndpointsResultOptions>? configure = null, Action<IArcanicEndpointsBuilder>? extra = null) =>
        EndpointTestHost.StartAsync(services =>
        {
            var builder = services.AddArcanicEndpoints()
                .AddEndpoint<GetProductEndpoint>()
                .AddEndpoint<DeleteProductEndpoint>()
                .AddEndpoint<GetProductNameEndpoint>()
                .AddResultMapping(configure);
            extra?.Invoke(builder);
        });

    private static Task<EndpointTestHost> StartWithProblemDetailsAsync() =>
        StartAsync(extra: static builder => builder.UseResponseFactory<ProblemDetailsEndpointResponseFactory>());

    [Fact]
    public async Task Get_SuccessfulResult_ReturnsOkEnvelopeWithTheValue()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.GetAsync("/products/7", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var envelope = await response.ReadEnvelopeAsync<ProductResponse>();
        Assert.True(envelope.IsSuccess);
        Assert.Equal("Request processed successfully.", envelope.Message);
        Assert.Equal(new ProductResponse(7, "Product 7"), envelope.Data);
        Assert.Null(envelope.Errors);
    }

    [Fact]
    public async Task Get_NotFound_ReturnsFailureEnvelopeWithTheErrorTypeAndDescription()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.GetAsync("/products/0", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var json = await response.ReadJsonAsync();
        Assert.False(json.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("NotFound", json.GetProperty("message").GetString());
        Assert.Equal(["Product 0 was not found."], json.GetProperty("errors").EnumerateArray().Select(static error => error.GetString()));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, json.GetProperty("data").ValueKind);
        Assert.True(json.TryGetProperty("timestamp", out _));
    }

    [Fact]
    public async Task Get_SeveralErrors_ListsEveryErrorDescription()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.GetAsync("/products/-1", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var envelope = await response.ReadEnvelopeAsync<object>();
        Assert.Equal("Validation", envelope.Message);
        Assert.Equal(["The id must be positive.", "The id is out of range."], envelope.Errors!);
    }

    [Fact]
    public async Task Get_NotFoundWithProblemDetailsFactory_ReturnsProblemDetailsWithTitleCodeDetailAndErrors()
    {
        // Arrange
        await using var host = await StartWithProblemDetailsAsync();

        // Act
        var response = await host.Client.GetAsync("/products/0", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.ReadJsonAsync();
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.Equal("NotFound", problem.GetProperty("title").GetString());
        Assert.Equal("Product 0 was not found.", problem.GetProperty("detail").GetString());
        Assert.Equal("Product.NotFound", problem.GetProperty("code").GetString());

        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal("Product.NotFound", error.GetProperty("code").GetString());
        Assert.Equal("Product 0 was not found.", error.GetProperty("message").GetString());
        Assert.False(error.TryGetProperty("property", out _));
    }

    [Fact]
    public async Task Get_SeveralErrorsWithProblemDetailsFactory_ListsEveryErrorWithTheMultipleErrorsDetail()
    {
        // Arrange
        await using var host = await StartWithProblemDetailsAsync();

        // Act
        var response = await host.Client.GetAsync("/products/-1", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.ReadJsonAsync();
        Assert.Equal("One or more errors occurred.", problem.GetProperty("detail").GetString());
        Assert.Equal("Product.Id", problem.GetProperty("code").GetString());
        Assert.Equal(
            ["Product.Id", "Product.Range"],
            problem.GetProperty("errors").EnumerateArray().Select(static error => error.GetProperty("code").GetString()));
    }

    [Theory]
    [InlineData(-2, HttpStatusCode.Conflict)]
    [InlineData(-3, HttpStatusCode.InternalServerError)]
    public async Task Get_DefaultMapping_UsesTheErrorTypeStatusCode(int id, HttpStatusCode expected)
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.GetAsync($"/products/{id}", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData(-2, HttpStatusCode.UnprocessableEntity)]
    [InlineData(-3, HttpStatusCode.ServiceUnavailable)]
    public async Task Get_CustomMapping_UsesTheConfiguredStatusCodes(int id, HttpStatusCode expected)
    {
        // Arrange
        await using var host = await StartAsync(static options =>
        {
            options.StatusCodes[ErrorType.Conflict] = StatusCodes.Status422UnprocessableEntity;
            options.FallbackStatusCode = StatusCodes.Status503ServiceUnavailable;
        });

        // Act
        var response = await host.Client.GetAsync($"/products/{id}", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Delete_SuccessfulUntypedResult_ReturnsOkEnvelopeWithoutData()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.DeleteAsync("/products/7", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var envelope = await response.ReadEnvelopeAsync<object>();
        Assert.True(envelope.IsSuccess);
        Assert.Null(envelope.Data);
    }

    [Fact]
    public async Task Delete_SuccessfulUntypedResultWithProblemDetailsFactory_ReturnsNoContent()
    {
        // Arrange
        await using var host = await StartWithProblemDetailsAsync();

        // Act
        var response = await host.Client.DeleteAsync("/products/7", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_FailedUntypedResult_ReturnsFailureEnvelope()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.DeleteAsync("/products/0", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var envelope = await response.ReadEnvelopeAsync<object>();
        Assert.False(envelope.IsSuccess);
        Assert.Equal("NotFound", envelope.Message);
        Assert.Equal(["Product 0 was not found."], envelope.Errors!);
    }

    [Fact]
    public async Task MapArcanicEndpoints_ResultResponses_DocumentTheSuccessEnvelope()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var endpoints = host.Endpoints;
        var get = endpoints.Single(static endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains("GET")
            && endpoint.RoutePattern.RawText == "products/{id:int}");
        var delete = endpoints.Single(static endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains("DELETE"));

        // Assert
        Assert.Contains(get.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
            static metadata => metadata.StatusCode == 200 && metadata.Type == typeof(ApiResponse<ProductResponse>));
        Assert.Contains(delete.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
            static metadata => metadata.StatusCode == 200 && metadata.Type == typeof(ApiResponse<object>));
    }

    [Fact]
    public async Task ToHttpResult_InAnIResultEndpoint_UsesTheRegisteredFormat()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var found = await host.Client.GetAsync("/products/7/name", TestContext.Current.CancellationToken);
        var missing = await host.Client.GetAsync("/products/0/name", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Product 7", await found.ReadDataAsync<string>());
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("NotFound", (await missing.ReadEnvelopeAsync<object>()).Message);
    }

    [Fact]
    public void ToHttpResult_WithoutResultMapping_ThrowsInvalidOperationException()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddArcanicEndpoints();
        using var provider = services.BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var failure = Arcanic.Result.Result.Failure(Error.NotFound("Product.NotFound", "Not found."));

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => failure.ToHttpResult(httpContext));

        // Assert
        Assert.Contains("AddResultMapping", exception.Message, StringComparison.Ordinal);
    }
}
