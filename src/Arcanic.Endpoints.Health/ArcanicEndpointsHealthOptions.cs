namespace Arcanic.Endpoints.Health;

/// <summary>
/// Configures the health endpoints added by <c>AddHealthEndpoints</c>.
/// </summary>
public class ArcanicEndpointsHealthOptions
{
    /// <summary>
    /// Gets or sets the path of the health (readiness) endpoint, which runs every registered health check.
    /// Defaults to <c>/health</c>.
    /// </summary>
    public string HealthPath { get; set; } = "/health";

    /// <summary>
    /// Gets or sets the path of the liveness endpoint, which runs only the checks tagged <see cref="LiveTag"/>, or
    /// <see langword="null"/> for no liveness endpoint. Defaults to <c>/alive</c>.
    /// </summary>
    /// <remarks>
    /// A liveness probe restarts the application when it fails, so it should only check the application itself: a
    /// database outage then never gets the application restarted. With no check tagged <see cref="LiveTag"/>, the
    /// endpoint answers <c>Healthy</c> as long as the application responds.
    /// </remarks>
    public string? AlivePath { get; set; } = "/alive";

    /// <summary>
    /// Gets or sets the tag of the checks the liveness endpoint runs. Defaults to <c>live</c>.
    /// </summary>
    public string LiveTag { get; set; } = "live";
}
