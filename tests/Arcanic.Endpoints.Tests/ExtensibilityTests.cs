using System.Net;
using Arcanic.Endpoints.Tests.Data;
using Arcanic.Endpoints.Tests.Data.Extensibility;
using Arcanic.Endpoints.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace Arcanic.Endpoints.Tests;

public sealed class ExtensibilityTests
{
    [Fact]
    public async Task AddConvention_EndpointWithRequest_DescribesTheMappedEndpoint()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<GetOrderEndpoint>().AddConvention<MarkerConvention>());

        // Act
        var descriptor = host.EndpointAt("/v1/orders/{id:guid}").Metadata.GetRequiredMetadata<ConventionMarker>().Descriptor;

        // Assert
        Assert.Equal(typeof(GetOrderEndpoint), descriptor.EndpointType);
        Assert.Equal(typeof(GetOrderRequest), descriptor.RequestType);
        Assert.Equal(typeof(OrderResponse), descriptor.ResponseType);
        Assert.Equal(RequestSource.Parameters, descriptor.RequestSource);
        Assert.Equal("{id:guid}", descriptor.Pattern);
        Assert.Equal(["GET"], descriptor.HttpMethods);
        Assert.Equal(typeof(OrdersGroup), descriptor.GroupType);
    }

    [Fact]
    public async Task AddConvention_EndpointWithoutRequest_HasNoRequestTypeOrSource()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<CurrentUserEndpoint>().AddConvention<MarkerConvention>());

        // Act
        var descriptor = host.EndpointAt("/me").Metadata.GetRequiredMetadata<ConventionMarker>().Descriptor;

        // Assert
        Assert.Null(descriptor.RequestType);
        Assert.Null(descriptor.RequestSource);
        Assert.Null(descriptor.GroupType);
        Assert.Equal(typeof(CurrentUserResponse), descriptor.ResponseType);
    }

    [Fact]
    public async Task AddConvention_RunsAfterTheDefinitionAndBeforeTheEndpointCallbacks()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints()
                .AddEndpoint<SummarizedEndpoint>()
                .AddEndpoint<CustomizedEndpoint>()
                .AddConvention<SummaryConvention>());

        // Act
        var summarized = host.EndpointAt("/summarized").Metadata.GetRequiredMetadata<IEndpointSummaryMetadata>();
        var customized = host.EndpointAt("/customized").Metadata.GetRequiredMetadata<IEndpointSummaryMetadata>();

        // Assert: the last summary added wins
        Assert.Equal(SummaryConvention.Summary, summarized.Summary);
        Assert.Equal(CustomizedEndpoint.Summary, customized.Summary);
    }

    [Fact]
    public async Task AddResponseConverter_MatchingResponseType_WritesAndDocumentsTheConvertedResponse()
    {
        // Arrange
        await using var host = await EndpointTestHost.StartAsync(static services =>
            services.AddArcanicEndpoints().AddEndpoint<PriceEndpoint>().AddResponseConverter<MoneyResponseConverter>());

        // Act
        var response = await host.Client.GetAsync("/price", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("12.50 EUR", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var produces = host.EndpointAt("/price").Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>();
        var ok = Assert.Single(produces, static metadata => metadata.StatusCode == StatusCodes.Status200OK);
        Assert.Equal(typeof(string), ok.Type);
        Assert.Equal(["text/plain"], ok.ContentTypes);
    }
}
