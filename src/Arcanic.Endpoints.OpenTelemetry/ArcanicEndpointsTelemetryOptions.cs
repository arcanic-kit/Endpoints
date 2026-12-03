namespace Arcanic.Endpoints;

/// <summary>
/// Options for <see cref="ArcanicEndpointsTelemetryBuilderExtensions.AddTelemetry"/>.
/// </summary>
public class ArcanicEndpointsTelemetryOptions
{
    /// <summary>
    /// Gets or sets whether endpoint and validation spans are added to the application's OpenTelemetry tracer provider.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool EnableTracing { get; set; } = true;

    /// <summary>
    /// Gets or sets whether endpoint metrics are added to the application's OpenTelemetry meter provider.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool EnableMetrics { get; set; } = true;

    /// <summary>
    /// Gets or sets whether exception messages are recorded in span statuses and exception events.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// Exception messages often contain user input. Set this to <see langword="false"/> to keep them out of your
    /// telemetry backend: failed spans still get the <c>Error</c> status, <c>error.type</c>, and the types and stack
    /// traces of the exception and its inner exceptions. The setting applies to the whole process, like the library's
    /// activity source.
    /// </remarks>
    public bool RecordExceptionMessages { get; set; } = true;
}
