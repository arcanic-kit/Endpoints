namespace Arcanic.Endpoints.Diagnostics;

/// <summary>
/// Names of the telemetry sources Arcanic Endpoints emits through <see cref="System.Diagnostics.ActivitySource"/>
/// and <see cref="System.Diagnostics.Metrics.Meter"/>.
/// </summary>
/// <remarks>
/// Nothing is recorded until a listener subscribes. With OpenTelemetry, call <c>AddTelemetry()</c> on the endpoints
/// builder (package <c>Arcanic.Endpoints.OpenTelemetry</c>), or subscribe manually with
/// <c>AddSource(ArcanicEndpointsDiagnostics.ActivitySourceName)</c> and <c>AddMeter(ArcanicEndpointsDiagnostics.MeterName)</c>.
/// </remarks>
public static class ArcanicEndpointsDiagnostics
{
    /// <summary>
    /// The name of the <see cref="System.Diagnostics.ActivitySource"/> that emits a span for every endpoint call
    /// (<c>Handle {Endpoint}</c>) and, with <c>Arcanic.Endpoints.FluentValidation</c>, for every request validation
    /// (<c>Validate {Request}</c>).
    /// </summary>
    public const string ActivitySourceName = "Arcanic.Endpoints";

    /// <summary>
    /// The name of the <see cref="System.Diagnostics.Metrics.Meter"/> that records endpoint metrics.
    /// </summary>
    public const string MeterName = "Arcanic.Endpoints";

    /// <summary>
    /// The name of the histogram recording the duration, in seconds, of every endpoint call: creating the endpoint,
    /// <c>HandleAsync</c> and converting its response. Request binding, filters and writing the response are not included;
    /// ASP.NET Core's <c>http.server.request.duration</c> covers the whole request.
    /// </summary>
    public const string HandleDurationMetricName = "arcanic.endpoints.handle.duration";
}
