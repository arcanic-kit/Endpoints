namespace Arcanic.Endpoints.Tests.Data.Invalid;

/// <summary>Declares no route.</summary>
public sealed class NoRouteEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint)
    {
    }

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("never");
}

/// <summary>Handles two request types.</summary>
public sealed class DoubleEndpoint : IEndpoint<string>, IEndpoint<int, string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("double");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("one");

    public Task<string> HandleAsync(int request, CancellationToken cancellationToken) => Task.FromResult("two");
}

/// <summary>Uses a group that is its own ancestor.</summary>
public sealed class CycleEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("cycle").InGroup<CycleAGroup>();

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("cycle");
}
