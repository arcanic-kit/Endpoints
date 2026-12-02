using System.Text.Json.Serialization;

namespace Arcanic.Endpoints.Responses;

/// <summary>
/// One error of an <see cref="EndpointProblem"/>.
/// </summary>
/// <param name="Code">A machine-readable code, for example <c>Order.NotFound</c> or <c>NotEmptyValidator</c>.</param>
/// <param name="Message">A human-readable message.</param>
/// <param name="Property">The request property the error is about, or <see langword="null"/> when it is not about one.</param>
public sealed record EndpointProblemError(
    string Code,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Property = null);
