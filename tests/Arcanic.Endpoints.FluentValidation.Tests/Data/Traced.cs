using System.Diagnostics;
using Arcanic.FluentValidation;

namespace Arcanic.Endpoints.FluentValidation.Tests.Data.Traced;

// Requests and endpoints used only by ValidationTracingTests: the library's activity source is process-wide, so tests
// running in parallel must not call them, or their spans would mix.

public sealed record TracedSignupRequest(string Email);

public sealed class TracedSignupRequestValidator : AbstractValidator<TracedSignupRequest>
{
    public TracedSignupRequestValidator() => RuleFor(static request => request.Email).NotEmpty();
}

/// <summary>Returns the parent span of <see cref="Activity.Current"/>, to check that it isn't the validation span.</summary>
public sealed class TracedSignupEndpoint : IEndpoint<TracedSignupRequest, string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Post("traced/signups");

    public Task<string> HandleAsync(TracedSignupRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(Activity.Current?.Parent?.DisplayName ?? string.Empty);
}

public sealed record TracedBrokenRequest(string Value);

public sealed class ThrowingTracedValidator : AbstractValidator<TracedBrokenRequest>
{
    public const string Message = "The validator failed.";

    public ThrowingTracedValidator() =>
        RuleFor(static request => request.Value).Must(static _ => throw new InvalidOperationException(Message));
}

public sealed class TracedBrokenEndpoint : IEndpoint<TracedBrokenRequest, string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Post("traced/broken");

    public Task<string> HandleAsync(TracedBrokenRequest request, CancellationToken cancellationToken) => Task.FromResult(request.Value);
}
