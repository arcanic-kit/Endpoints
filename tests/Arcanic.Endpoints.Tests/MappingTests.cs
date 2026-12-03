using System.Net;
using Arcanic.Endpoints.Responses;
using Arcanic.Endpoints.Tests.Data;
using Arcanic.Endpoints.Tests.Data.Definitions;
using Arcanic.Endpoints.Tests.Data.Invalid;
using Arcanic.Endpoints.TestSupport;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Tests;

public sealed class MappingTests
{
    [Fact]
    public async Task MapArcanicEndpoints_NestedGroups_PrefixesTheRouteAndAddsTheGroupTags()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<CreateOrderEndpoint>().AddEndpoint<GetOrderEndpoint>());

        // Act
        var create = host.EndpointAt("/v1/orders/");
        var get = host.EndpointAt("/v1/orders/{id:guid}");

        // Assert
        Assert.Contains("Orders", create.Metadata.GetRequiredMetadata<ITagsMetadata>().Tags);
        Assert.Contains("Orders", get.Metadata.GetRequiredMetadata<ITagsMetadata>().Tags);
    }

    [Fact]
    public async Task MapArcanicEndpoints_Definition_AppliesNameSummaryDescriptionTagsAndProblems()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<DocumentedEndpoint>());

        // Act
        var endpoint = host.EndpointAt("/v1/admin/documented");

        // Assert
        Assert.Equal("Documented", endpoint.Metadata.GetRequiredMetadata<IEndpointNameMetadata>().EndpointName);
        Assert.Equal("A summary", endpoint.Metadata.GetRequiredMetadata<IEndpointSummaryMetadata>().Summary);
        Assert.Equal("A description", endpoint.Metadata.GetRequiredMetadata<IEndpointDescriptionMetadata>().Description);
        Assert.Contains("Extra", endpoint.Metadata.GetOrderedMetadata<ITagsMetadata>().SelectMany(static tags => tags.Tags));

        var produces = endpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>();
        Assert.Contains(produces, static metadata => metadata.StatusCode == 200 && metadata.Type == typeof(ApiResponse<string>));
        Assert.Contains(produces, static metadata => metadata.StatusCode == 404 && metadata.Type == typeof(ApiResponse<object>));
        Assert.Contains(produces, static metadata => metadata.StatusCode == 409);
    }

    [Fact]
    public async Task MapArcanicEndpoints_GroupPolicyAndEndpointAllowAnonymous_KeepsBothInOrder()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<DocumentedEndpoint>());

        // Act
        var endpoint = host.EndpointAt("/v1/admin/documented");

        // Assert
        Assert.Contains(endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(), static data => data.Policy == "admin");
        Assert.NotNull(endpoint.Metadata.GetMetadata<IAllowAnonymous>());
    }

    [Fact]
    public async Task MapArcanicEndpoints_RequireAuthorizationCalledTwice_RequiresEveryPolicy()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<SecuredEndpoint>());

        // Act
        var policies = host.EndpointAt("/secured").Metadata.GetOrderedMetadata<IAuthorizeData>().Select(static data => data.Policy);

        // Assert
        Assert.Equal(["reader", "writer"], policies);
    }

    [Fact]
    public async Task MapArcanicEndpoints_RequireAuthorizationWithoutPolicy_RequiresTheDefaultPolicy()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<AuthenticatedEndpoint>());

        // Act
        var authorize = Assert.Single(host.EndpointAt("/authenticated").Metadata.GetOrderedMetadata<IAuthorizeData>());

        // Assert
        Assert.Null(authorize.Policy);
    }

    [Fact]
    public async Task MapArcanicEndpoints_GroupAllowAnonymousAndConfigure_AppliesToItsEndpoints()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<PublicStatusEndpoint>());

        // Act
        var endpoint = host.EndpointAt("/public/status");

        // Assert
        Assert.NotNull(endpoint.Metadata.GetMetadata<IAllowAnonymous>());
        Assert.NotNull(endpoint.Metadata.GetMetadata<GroupMarker>());
    }

    [Fact]
    public async Task MapArcanicEndpoints_TypedUnionResult_IsWrittenAsIsAndDocumentsItself()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<GetNoteEndpoint>());

        // Act
        var found = await host.Client.GetAsync("/notes/7", TestContext.Current.CancellationToken);
        var missing = await host.Client.GetAsync("/notes/0", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Equal(new NoteResponse(7, "hello"), await found.Content.ReadFromJsonAsync<NoteResponse>(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var produces = host.EndpointAt("/notes/{id:int}").Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>();
        Assert.Contains(produces, static metadata => metadata.StatusCode == 200 && metadata.Type == typeof(NoteResponse));
        Assert.Contains(produces, static metadata => metadata.StatusCode == 404);
    }

    [Fact]
    public async Task MapArcanicEndpoints_MapWhenFalse_DoesNotMapTheEndpoint()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<OptionalEndpoint>());

        // Act
        var response = await host.Client.GetAsync("/optional", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(host.Endpoints);
    }

    [Fact]
    public async Task MapArcanicEndpoints_MapWhenTrue_MapsTheEndpoint()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
        {
            services.AddSingleton<OptionalFeature>();
            services.AddArcanicEndpoints().AddEndpoint<OptionalEndpoint>();
        });

        // Act
        var body = await host.Client.GetDataAsync<string>("/optional", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("optional", body);
    }

    [Fact]
    public async Task MapArcanicEndpoints_CustomResponseFactory_WrapsTheValueAndDocumentsTheEnvelope()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<CreateOrderEndpoint>().UseResponseFactory<EnvelopeResponseFactory>());

        // Act
        var response = await host.Client.PostAsJsonAsync("/v1/orders", new CreateOrderRequest("book", 2), TestContext.Current.CancellationToken);

        // Assert
        var envelope = await response.Content.ReadFromJsonAsync<Envelope<OrderResponse>>(TestContext.Current.CancellationToken);
        Assert.Equal(new Envelope<OrderResponse>(true, new OrderResponse(CreateOrderEndpoint.CreatedId, "book", 2)), envelope);

        var produces = host.EndpointAt("/v1/orders/").Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>();
        Assert.Contains(produces, static metadata => metadata.StatusCode == 200 && metadata.Type == typeof(Envelope<OrderResponse>));
    }

    [Fact]
    public async Task MapArcanicEndpoints_UnderARouteGroup_PrefixesEveryEndpoint()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(
            static services => services.AddArcanicEndpoints().AddEndpoint<GetNoteEndpoint>(),
            static app => app.MapGroup("api").MapArcanicEndpoints());

        // Act
        var response = await host.Client.GetAsync("/api/notes/1", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MapArcanicEndpoints_EndpointWithoutRoute_ThrowsInvalidOperationException()
    {
        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<NoRouteEndpoint>()));

        // Assert
        Assert.Contains("declares no route", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MapArcanicEndpoints_GroupCycle_ThrowsInvalidOperationException()
    {
        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<CycleEndpoint>()));

        // Assert
        Assert.Contains("its own ancestor", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MapArcanicEndpoints_NotRegistered_ThrowsInvalidOperationException()
    {
        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => EndpointTestHost.StartAsync(static _ => { }));

        // Assert
        Assert.Contains("AddArcanicEndpoints", exception.Message, StringComparison.Ordinal);
    }
}
