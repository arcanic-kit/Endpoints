namespace Arcanic.Endpoints.Responses;

/// <summary>
/// A failure to report to the client, independent of the response format. The <see cref="IEndpointResponseFactory"/>
/// turns it into an HTTP response.
/// </summary>
/// <param name="StatusCode">The HTTP status code, for example <c>404</c>.</param>
/// <param name="Title">A short, human-readable summary of the problem type.</param>
public sealed record EndpointProblem(int StatusCode, string Title)
{
    /// <summary>
    /// Gets an explanation specific to this occurrence of the problem, or <see langword="null"/>.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// Gets a machine-readable code for the problem, for example <c>Order.NotFound</c>, or <see langword="null"/>.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>
    /// Gets the individual errors, in the order they were reported. Errors that name a
    /// <see cref="EndpointProblemError.Property"/> make the problem a validation problem.
    /// </summary>
    public IReadOnlyList<EndpointProblemError> Errors { get; init; } = [];
}
