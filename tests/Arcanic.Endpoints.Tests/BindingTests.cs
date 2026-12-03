using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Arcanic.Endpoints.Internal;
using Arcanic.Endpoints.Tests.Data;
using Arcanic.Endpoints.Tests.Data.Definitions;
using Arcanic.Endpoints.TestSupport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Tests;

public sealed class BindingTests
{
    private static Task<EndpointTestHost> StartAsync(Action<WebApplication>? configureApp = null) =>
        EndpointTestHost.StartAsync(
            static services => services.AddArcanicEndpoints()
                .AddEndpoint<CreateOrderEndpoint>()
                .AddEndpoint<GetOrderEndpoint>()
                .AddEndpoint<UpdateOrderEndpoint>()
                .AddEndpoint<UploadEndpoint>()
                .AddEndpoint<CurrentUserEndpoint>(),
            configureApp);

    [Fact]
    public async Task Post_PlainRecord_BindsTheBodyAndReturnsOk()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/v1/orders", new CreateOrderRequest("book", 2), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(new OrderResponse(CreateOrderEndpoint.CreatedId, "book", 2), order);
    }

    [Fact]
    public async Task Get_Record_BindsTheRouteAndTheQueryString()
    {
        // Arrange
        await using var host = await StartAsync();
        var id = Guid.NewGuid();

        // Act
        var order = await host.Client.GetFromJsonAsync<OrderResponse>($"/v1/orders/{id}?product=pen", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new OrderResponse(id, "pen", 1), order);
    }

    [Fact]
    public async Task Put_RouteAndBodyAttributes_BindsBoth()
    {
        // Arrange
        await using var host = await StartAsync();
        var id = Guid.NewGuid();

        // Act
        var response = await host.Client.PutAsJsonAsync($"/v1/orders/{id}", new UpdateOrderBody("lamp", 3), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(new OrderResponse(id, "lamp", 3), order);
    }

    [Fact]
    public async Task Post_FormFile_BindsTheForm()
    {
        // Arrange
        await using var host = await StartAsync();
        using var file = new ByteArrayContent([1, 2, 3, 4]);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var form = new MultipartFormDataContent { { file, "file", "photo.png" } };

        // Act
        var response = await host.Client.PostAsync("/files", form, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var upload = await response.Content.ReadFromJsonAsync<UploadResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(new UploadResponse("photo.png", 4), upload);
    }

    [Fact]
    public async Task Get_EndpointWithoutRequest_ReadsTheUserFromTheContext()
    {
        // Arrange
        await using var host = await StartAsync(static app =>
        {
            app.Use((httpContext, next) =>
            {
                httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "ada")], "test"));
                return next(httpContext);
            });
            app.MapArcanicEndpoints();
        });

        // Act
        var user = await host.Client.GetFromJsonAsync<CurrentUserResponse>("/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new CurrentUserResponse("ada"), user);
    }

    [Fact]
    public async Task Post_MissingBody_ReturnsBadRequest()
    {
        // Arrange: binding failures throw in Development; answer them with 400 whatever the machine's environment
        await using var host = await EndpointTestHost.StartAsync(static services =>
        {
            services.Configure<RouteHandlerOptions>(static options => options.ThrowOnBadRequest = false);
            services.AddArcanicEndpoints().AddEndpoint<CreateOrderEndpoint>();
        });
        using var empty = new StringContent(string.Empty, null, "application/json");

        // Act
        var response = await host.Client.PostAsync("/v1/orders", empty, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_BindFromParameters_ReadsTheQueryStringInsteadOfTheBody()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services => services.AddArcanicEndpoints().AddEndpoint<SearchEndpoint>());

        // Act
        var response = await host.Client.PostAsync("/search?term=lamp&page=2", content: null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new SearchResponse("lamp", 2), await response.Content.ReadFromJsonAsync<SearchResponse>(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void BindFrom_UndefinedSource_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var definition = new EndpointDefinition(typeof(SearchEndpoint));

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => definition.BindFrom((RequestSource)42));
    }

    [Fact]
    public async Task Patch_PlainRecord_BindsTheBody()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services => services.AddArcanicEndpoints().AddEndpoint<RenameEndpoint>());

        // Act
        var response = await host.Client.PatchAsJsonAsync("/rename", new RenameRequest("desk"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("desk", await response.Content.ReadFromJsonAsync<string>(TestContext.Current.CancellationToken));
        Assert.Equal(["PATCH"], host.EndpointAt("/rename").Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods);
    }

    [Theory]
    [InlineData("GET", RequestSource.Parameters)]
    [InlineData("DELETE", RequestSource.Parameters)]
    [InlineData("POST", RequestSource.Body)]
    [InlineData("PATCH", RequestSource.Body)]
    public void Resolve_PlainRecord_DependsOnTheHttpMethod(string httpMethod, RequestSource expected)
    {
        // Act
        var source = RequestSourceResolver.Resolve(typeof(CreateOrderRequest), [httpMethod]);

        // Assert
        Assert.Equal(expected, source);
    }

    [Fact]
    public void Resolve_PostWithBindingAttributes_ReturnsParameters()
    {
        // Act
        var source = RequestSourceResolver.Resolve(typeof(UpdateOrderRequest), ["PUT"]);

        // Assert
        Assert.Equal(RequestSource.Parameters, source);
    }

    [Fact]
    public void Resolve_PostWithFormFile_ReturnsForm()
    {
        // Act
        var source = RequestSourceResolver.Resolve(typeof(UploadRequest), ["POST"]);

        // Assert
        Assert.Equal(RequestSource.Form, source);
    }
}
