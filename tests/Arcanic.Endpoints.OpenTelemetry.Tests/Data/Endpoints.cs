namespace Arcanic.Endpoints.OpenTelemetry.Tests.Data;

public sealed class PingEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("ping");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("pong");
}

/// <summary>Throws an exception whose message holds user input.</summary>
public sealed class FailingEndpoint : IEndpoint<string>
{
    public const string Message = "secret user input";

    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("failing");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => throw new InvalidOperationException(Message);
}
