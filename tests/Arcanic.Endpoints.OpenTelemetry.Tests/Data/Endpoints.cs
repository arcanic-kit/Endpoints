using System.Runtime.CompilerServices;

namespace Arcanic.Endpoints.OpenTelemetry.Tests.Data;

public sealed class PingEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("ping");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("pong");
}

/// <summary>Throws an exception whose message, like its inner exception's, holds user input.</summary>
public sealed class FailingEndpoint : IEndpoint<string>
{
    public const string Message = "secret user input";
    public const string InnerMessage = "inner secret input";

    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("failing");

    public Task<string> HandleAsync(CancellationToken cancellationToken)
    {
        try
        {
            ParseInput();
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(Message, exception);
        }

        return Task.FromResult("unreachable");
    }

    // Not inlined, so the inner exception's stack trace names it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ParseInput() => throw new FormatException(InnerMessage);
}
