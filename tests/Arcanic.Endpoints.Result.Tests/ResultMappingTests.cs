using System.Net;
using System.Net.Http.Json;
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

    [Fact]
    public async Task Get_SuccessfulResult_ReturnsOkWithTheValue()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.GetAsync("/products/7", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new ProductResponse(7, "Product 7"), await response.Content.ReadFromJsonAsync<ProductResponse>(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Get_NotFound_ReturnsProblemDetailsWithTitleCodeDetailAndErrors()
    {
        // Arrange
        await using var host = await StartAsync();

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
    public async Task Get_SeveralErrors_ListsEveryErrorWithTheMultipleErrorsDetail()
    {
        // Arrange
        await using var host = await StartAsync();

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
    public async Task Delete_SuccessfulUntypedResult_ReturnsNoContent()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.DeleteAsync("/products/7", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_FailedUntypedResult_ReturnsProblem()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.DeleteAsync("/products/0", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Product.NotFound", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task MapArcanicEndpoints_ResultResponses_DocumentTheSuccessResponse()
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
            static metadata => metadata.StatusCode == 200 && metadata.Type == typeof(ProductResponse));
        Assert.Contains(delete.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
            static metadata => metadata.StatusCode == 204);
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
        Assert.Equal("Product 7", await found.Content.ReadFromJsonAsync<string>(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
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

    [Fact]
    public async Task CustomResponseFactory_ExistingEnvelopeContract_IsKeptForSuccessesAndFailures()
    {
        // Arrange: an API that wraps every response in ApiResponse<T>, with 200 also for results without data
        await using var host = await StartAsync(extra: static builder => builder.UseResponseFactory<ApiResponseFactory>());

        // Act
        var found = await host.Client.GetAsync("/products/7", TestContext.Current.CancellationToken);
        var deleted = await host.Client.DeleteAsync("/products/7", TestContext.Current.CancellationToken);
        var missing = await host.Client.GetAsync("/products/0", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        var success = await found.Content.ReadFromJsonAsync<ApiResponse<ProductResponse>>(TestContext.Current.CancellationToken);
        Assert.True(success!.IsSuccess);
        Assert.Equal(new ProductResponse(7, "Product 7"), success.Data);

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.True((await deleted.Content.ReadFromJsonAsync<ApiResponse<object>>(TestContext.Current.CancellationToken))!.IsSuccess);

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var failure = await missing.Content.ReadFromJsonAsync<ApiResponse<object>>(TestContext.Current.CancellationToken);
        Assert.False(failure!.IsSuccess);
        Assert.Equal("NotFound", failure.Message);
        Assert.Equal(["Product 0 was not found."], failure.Errors);
    }
}
