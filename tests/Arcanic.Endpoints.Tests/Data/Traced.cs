using System.Diagnostics;

namespace Arcanic.Endpoints.Tests.Data.Traced;

// Endpoints used only by TracingTests: the library's activity source is process-wide, and spans are looked up by
// name, so other tests must not call them.

public sealed record TracedRequest(string Value);

/// <param name="Value">The request value.</param>
/// <param name="CurrentSpan">The name of <see cref="Activity.Current"/> while the endpoint ran.</param>
public sealed record TracedResponse(string Value, string? CurrentSpan);

public sealed class TracedEndpoint : IEndpoint<TracedRequest, TracedResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Post("traced");

    public Task<TracedResponse> HandleAsync(TracedRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new TracedResponse(request.Value, Activity.Current?.DisplayName));
}

public sealed class TracedWithoutRequestEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("traced/ping");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("pong");
}

public sealed class FailingTracedEndpoint : IEndpoint<string>
{
    public const string Message = "The traced endpoint failed.";

    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("traced/failing");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => throw new InvalidOperationException(Message);
}

/// <summary>Never registered, so <see cref="UnresolvableTracedEndpoint"/> can't be created.</summary>
public sealed class UnregisteredDependency;

public sealed class UnresolvableTracedEndpoint(UnregisteredDependency dependency) : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("traced/unresolvable");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult(dependency.ToString()!);
}

public sealed class GenericTracedEndpoint<TValue> : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("traced/generic");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult(typeof(TValue).Name);
}

/// <summary>Waits until its request is aborted; <see cref="Started"/> completes once it runs.</summary>
public sealed class AbortedTracedEndpoint : IEndpoint<string>
{
    public static readonly TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("traced/aborted");

    public async Task<string> HandleAsync(CancellationToken cancellationToken)
    {
        Started.TrySetResult();
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return "unreachable";
    }
}
