namespace Arcanic.Endpoints.Tests.Data.Scanning;

public sealed class PublicPingEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("ping/public");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("public");
}

internal sealed class InternalPingEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("ping/internal");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("internal");
}

public abstract class AbstractPingEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("ping/abstract");

    public abstract Task<string> HandleAsync(CancellationToken cancellationToken);
}
