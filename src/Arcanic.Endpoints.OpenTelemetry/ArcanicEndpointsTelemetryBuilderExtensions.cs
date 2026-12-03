using Arcanic.Endpoints.Diagnostics;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Arcanic.Endpoints;

/// <summary>
/// Registers OpenTelemetry support on <see cref="IArcanicEndpointsBuilder"/>.
/// </summary>
public static class ArcanicEndpointsTelemetryBuilderExtensions
{
    /// <summary>
    /// Sends the endpoints' spans and metrics to the application's OpenTelemetry pipeline.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <param name="configure">Chooses whether tracing and metrics are enabled, and whether exception messages are recorded.</param>
    /// <returns>The builder.</returns>
    /// <remarks>
    /// <para>
    /// Every endpoint call becomes a span (for example <c>Handle CreateProductEndpoint</c>) under ASP.NET Core's request
    /// span, and is recorded in the <c>arcanic.endpoints.handle.duration</c> histogram. With
    /// <c>Arcanic.Endpoints.FluentValidation</c>, every request validation becomes a <c>Validate {Request}</c> span too.
    /// </para>
    /// <para>
    /// This only subscribes the library's sources to the tracer and meter providers the application builds with
    /// <c>services.AddOpenTelemetry()</c>. The application still configures those providers and their exporters,
    /// for example with <c>.UseOtlpExporter()</c>. Without OpenTelemetry set up, this method has no effect.
    /// Calling it more than once is harmless.
    /// </para>
    /// </remarks>
    public static IArcanicEndpointsBuilder AddTelemetry(this IArcanicEndpointsBuilder builder, Action<ArcanicEndpointsTelemetryOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new ArcanicEndpointsTelemetryOptions();
        configure?.Invoke(options);

        EndpointTelemetry.RecordExceptionMessages = options.RecordExceptionMessages;

        if (options.EnableTracing)
        {
            builder.Services.ConfigureOpenTelemetryTracerProvider(static tracing =>
                tracing.AddSource(ArcanicEndpointsDiagnostics.ActivitySourceName));
        }

        if (options.EnableMetrics)
        {
            builder.Services.ConfigureOpenTelemetryMeterProvider(static metrics =>
                metrics.AddMeter(ArcanicEndpointsDiagnostics.MeterName));
        }

        return builder;
    }
}
