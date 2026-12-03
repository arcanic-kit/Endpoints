using System.Net;
using Arcanic.Endpoints.FluentValidation.Tests.Data;
using Arcanic.Endpoints.Responses;
using Arcanic.Endpoints.TestSupport;
using Arcanic.FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.FluentValidation.Tests;

public sealed class ValidationTests
{
    private static Task<EndpointTestHost> StartAsync(
        ServiceLifetime validatorLifetime = ServiceLifetime.Scoped,
        Action<ArcanicEndpointsValidationOptions>? configure = null) =>
        EndpointTestHost.StartAsync(services =>
        {
            services.AddSingleton<CallCounter>();
            services.AddArcanicFluentValidation(options => options.ValidatorLifetime = validatorLifetime)
                .AddValidator<CreateCustomerRequest, CreateCustomerRequestValidator>()
                .AddValidator<SearchCustomersRequest, SearchCustomersRequestValidator>();
            services.AddArcanicEndpoints()
                .AddEndpoint<CreateCustomerEndpoint>()
                .AddEndpoint<SearchCustomersEndpoint>()
                .AddEndpoint<PingEndpoint>()
                .AddValidation(configure);
        });

    [Fact]
    public async Task Post_InvalidBody_ReturnsFailureEnvelopeWithoutCallingTheEndpoint()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/customers", new CreateCustomerRequest("", 0), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var envelope = await response.ReadEnvelopeAsync<object>();
        Assert.False(envelope.IsSuccess);
        Assert.Equal("Validation failed.", envelope.Message);
        Assert.Equal(["'Name' must not be empty.", "'Age' must be greater than '0'."], envelope.Errors!);

        Assert.Equal(0, host.App.Services.GetRequiredService<CallCounter>().Calls);
    }

    [Fact]
    public async Task Post_ValidBody_CallsTheEndpoint()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/customers", new CreateCustomerRequest("Ada", 36), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new CustomerResponse("Ada", 36), await response.ReadDataAsync<CustomerResponse>());
        Assert.Equal(1, host.App.Services.GetRequiredService<CallCounter>().Calls);
    }

    [Fact]
    public async Task Get_InvalidQueryString_ReturnsFailureEnvelope()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var invalid = await host.Client.GetAsync("/customers?take=500", TestContext.Current.CancellationToken);
        var valid = await host.Client.GetAsync("/customers?take=10&name=Ada", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.StartsWith("'Take' must be between 1 and 100.", Assert.Single((await invalid.ReadEnvelopeAsync<object>()).Errors!), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
    }

    [Fact]
    public async Task Post_SingletonValidator_ValidatesTheRequest()
    {
        // Arrange
        await using var host = await StartAsync(ServiceLifetime.Singleton);

        // Act
        var response = await host.Client.PostAsJsonAsync("/customers", new CreateCustomerRequest("", 1), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_CustomOptions_UsesTheConfiguredStatusAndTitle()
    {
        // Arrange
        await using var host = await StartAsync(configure: static options =>
        {
            options.StatusCode = StatusCodes.Status422UnprocessableEntity;
            options.Title = "Invalid customer.";
        });

        // Act
        var response = await host.Client.PostAsJsonAsync("/customers", new CreateCustomerRequest("", 1), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Invalid customer.", (await response.ReadEnvelopeAsync<object>()).Message);
    }

    [Fact]
    public async Task MapArcanicEndpoints_ValidatedEndpoint_DocumentsTheValidationFailure()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var validated = host.Endpoints.Single(static endpoint => endpoint.DisplayName!.Contains("POST customers", StringComparison.Ordinal));
        var unvalidated = host.EndpointAt("/ping");

        // Assert
        Assert.Contains(validated.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
            static metadata => metadata.StatusCode == 400 && metadata.Type == typeof(ApiResponse<object>));
        Assert.DoesNotContain(unvalidated.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
            static metadata => metadata.StatusCode == 400);
    }

    [Fact]
    public async Task Post_EndpointWithoutValidator_IsNotFiltered()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/ping", new PingRequest(""), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("", await response.ReadDataAsync<string>());
    }
}
