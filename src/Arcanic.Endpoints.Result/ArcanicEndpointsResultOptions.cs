using Arcanic.Result;

namespace Arcanic.Endpoints;

/// <summary>
/// Configures how failed results become HTTP responses.
/// </summary>
public class ArcanicEndpointsResultOptions
{
    /// <summary>
    /// Gets the status code of each error type. A failed result uses the status code of its first error.
    /// </summary>
    /// <remarks>
    /// Defaults: <see cref="ErrorType.Validation"/> 400, <see cref="ErrorType.Unauthorized"/> 401,
    /// <see cref="ErrorType.Forbidden"/> 403, <see cref="ErrorType.NotFound"/> 404, <see cref="ErrorType.Conflict"/> 409.
    /// <see cref="ErrorType.Failure"/> and any type missing here use <see cref="FallbackStatusCode"/>.
    /// </remarks>
    public IDictionary<ErrorType, int> StatusCodes { get; } = new Dictionary<ErrorType, int>
    {
        [ErrorType.Validation] = Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest,
        [ErrorType.Unauthorized] = Microsoft.AspNetCore.Http.StatusCodes.Status401Unauthorized,
        [ErrorType.Forbidden] = Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden,
        [ErrorType.NotFound] = Microsoft.AspNetCore.Http.StatusCodes.Status404NotFound,
        [ErrorType.Conflict] = Microsoft.AspNetCore.Http.StatusCodes.Status409Conflict,
    };

    /// <summary>
    /// Gets or sets the status code of error types missing from <see cref="StatusCodes"/>. Defaults to <c>500</c>.
    /// </summary>
    public int FallbackStatusCode { get; set; } = Microsoft.AspNetCore.Http.StatusCodes.Status500InternalServerError;

    /// <summary>
    /// Gets or sets the detail of a problem with several errors. Defaults to <c>One or more errors occurred.</c>
    /// A problem with a single error uses the error's description.
    /// </summary>
    public string MultipleErrorsDetail { get; set; } = "One or more errors occurred.";

    /// <summary>
    /// Gets the status code of an error type.
    /// </summary>
    /// <param name="errorType">The error type.</param>
    /// <returns>The status code from <see cref="StatusCodes"/>, or <see cref="FallbackStatusCode"/>.</returns>
    public int GetStatusCode(ErrorType errorType) =>
        StatusCodes.TryGetValue(errorType, out var statusCode) ? statusCode : FallbackStatusCode;
}
