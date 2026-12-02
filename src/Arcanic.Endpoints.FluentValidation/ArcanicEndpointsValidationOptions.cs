namespace Arcanic.Endpoints;

/// <summary>
/// Configures the problem written for an invalid request.
/// </summary>
public class ArcanicEndpointsValidationOptions
{
    /// <summary>
    /// Gets or sets the status code of an invalid request. Defaults to <c>400</c>.
    /// </summary>
    public int StatusCode { get; set; } = Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest;

    /// <summary>
    /// Gets or sets the problem title. Defaults to <c>Validation failed.</c>
    /// </summary>
    public string Title { get; set; } = "Validation failed.";

    /// <summary>
    /// Gets or sets the problem detail. Defaults to <c>One or more validation errors occurred.</c>
    /// </summary>
    public string? Detail { get; set; } = "One or more validation errors occurred.";
}
