using Arcanic.Endpoints.Responses;
using Arcanic.Endpoints.Tests.Data;
using Arcanic.Endpoints.Tests.Data.Extensibility;
using Arcanic.Endpoints.Tests.Data.Invalid;
using Arcanic.Endpoints.Tests.Data.Scanning;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Tests;

public sealed class RegistrationTests
{
    private static bool InScanningNamespace(Type type) => type.Namespace == typeof(PublicPingEndpoint).Namespace;

    [Fact]
    public void AddEndpoints_Assembly_RegistersPublicConcreteEndpointsWithTheConfiguredLifetime()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services
            .AddArcanicEndpoints(configuration => configuration.EndpointLifetime = ServiceLifetime.Transient)
            .AddEndpoints(typeof(RegistrationTests).Assembly, InScanningNamespace);

        // Assert
        var descriptor = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(PublicPingEndpoint));
        Assert.Equal(ServiceLifetime.Transient, descriptor.Lifetime);
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(InternalPingEndpoint));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(AbstractPingEndpoint));
    }

    [Fact]
    public void AddEndpoints_IncludeInternalTypes_RegistersInternalEndpoints()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services
            .AddArcanicEndpoints(configuration => configuration.IncludeInternalTypes = true)
            .AddEndpoints(typeof(RegistrationTests).Assembly, InScanningNamespace);

        // Assert
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(InternalPingEndpoint));
    }

    [Fact]
    public void AddEndpointsFromAssemblyContaining_Marker_ScansTheMarkersAssembly()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddArcanicEndpoints().AddEndpointsFromAssemblyContaining<RegistrationTests>(InScanningNamespace);

        // Assert
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(PublicPingEndpoint));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(InternalPingEndpoint));
    }

    [Fact]
    public void AddConventionAndAddResponseConverter_CalledTwice_RegisterEachOnce()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddArcanicEndpoints()
            .AddConvention<MarkerConvention>()
            .AddConvention<MarkerConvention>()
            .AddResponseConverter<MoneyResponseConverter>()
            .AddResponseConverter<MoneyResponseConverter>();

        // Assert
        Assert.Single(services, static descriptor => descriptor.ImplementationType == typeof(MarkerConvention));
        Assert.Single(services, static descriptor => descriptor.ImplementationType == typeof(MoneyResponseConverter));
    }

    [Fact]
    public void AddEndpoint_CalledTwice_RegistersTheEndpointOnce()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddArcanicEndpoints().AddEndpoint<CreateOrderEndpoint>().AddEndpoint<CreateOrderEndpoint>();
        services.AddArcanicEndpoints().AddEndpoint<CreateOrderEndpoint>();

        // Assert
        var descriptor = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(CreateOrderEndpoint));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AddEndpoint_SeveralEndpointInterfaces_ThrowsInvalidOperationException()
    {
        // Arrange
        var builder = new ServiceCollection().AddArcanicEndpoints();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => builder.AddEndpoint<DoubleEndpoint>());

        // Assert
        Assert.Contains("several endpoint interfaces", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddArcanicEndpoints_UndefinedLifetime_ThrowsInvalidOperationException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            services.AddArcanicEndpoints(configuration => configuration.EndpointLifetime = (ServiceLifetime)42));
    }

    [Fact]
    public void AddArcanicEndpoints_Default_RegistersTheDefaultResponseFactoryAndTheContext()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddArcanicEndpoints();

        // Act
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        // Assert
        Assert.IsType<DefaultEndpointResponseFactory>(provider.GetRequiredService<IEndpointResponseFactory>());
        Assert.Same(
            scope.ServiceProvider.GetRequiredService<EndpointContext>(),
            scope.ServiceProvider.GetRequiredService<IEndpointContext>());
    }

    [Fact]
    public void UseResponseFactory_CustomFactory_ReplacesTheDefault()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddArcanicEndpoints().UseResponseFactory<EnvelopeResponseFactory>();

        // Assert
        using var provider = services.BuildServiceProvider();
        Assert.IsType<EnvelopeResponseFactory>(provider.GetRequiredService<IEndpointResponseFactory>());
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IEndpointResponseFactory));
    }

    [Fact]
    public void EndpointContext_WithoutRequest_ThrowsInvalidOperationException()
    {
        // Arrange
        var context = new EndpointContext();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => context.HttpContext);
    }
}
