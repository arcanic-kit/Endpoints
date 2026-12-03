using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using Arcanic.Endpoints.Diagnostics;
using Arcanic.Endpoints.OpenTelemetry.Tests.Data;
using Arcanic.Endpoints.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Arcanic.Endpoints.OpenTelemetry.Tests;

/// <summary>
/// Exercises <c>AddTelemetry()</c> against the OpenTelemetry SDK.
/// </summary>
/// <remarks>
/// The tests of a class run one at a time, and <see cref="TelemetryCollection"/> runs on its own, so each test's
/// providers see only its own requests. Metrics are exported only when a test flushes them.
/// </remarks>
[Collection(TelemetryCollection.Name)]
public sealed class OpenTelemetryIntegrationTests : IDisposable
{
    // Spans end on the server's threads, while the test reads them: hence a concurrent queue.
    private readonly ConcurrentQueue<Activity> _spans = new();
    private readonly List<Metric> _metrics = [];

    [Fact]
    public async Task AddTelemetry_ExportsEndpointSpansAndMetrics()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry());

        // Act
        var response = await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["Handle PingEndpoint"], EndpointSpanNames());
        Assert.NotEmpty(ExportedDurationPoints(host, typeof(PingEndpoint)));
    }

    [Fact]
    public async Task WithoutAddTelemetry_ExportsNoEndpointTelemetry()
    {
        // Arrange
        await using var host = await StartAsync(static _ => { });

        // Act
        await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(EndpointSpanNames());
        Assert.Empty(ExportedDurationPoints(host, typeof(PingEndpoint)));
    }

    [Fact]
    public async Task AddTelemetry_WithMetricsDisabled_ExportsSpansOnly()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry(static options => options.EnableMetrics = false));

        // Act
        await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["Handle PingEndpoint"], EndpointSpanNames());
        Assert.Empty(ExportedDurationPoints(host, typeof(PingEndpoint)));
    }

    [Fact]
    public async Task AddTelemetry_WithTracingDisabled_ExportsMetricsOnly()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry(static options => options.EnableTracing = false));

        // Act
        await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(EndpointSpanNames());
        Assert.NotEmpty(ExportedDurationPoints(host, typeof(PingEndpoint)));
    }

    [Fact]
    public async Task AddTelemetry_CalledTwice_ExportsEachSpanOnce()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry().AddTelemetry());

        // Act
        await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["Handle PingEndpoint"], EndpointSpanNames());
    }

    [Fact]
    public async Task AddTelemetry_WithAspNetCoreInstrumentation_NestsTheEndpointSpanUnderTheRequestSpan()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry(), aspNetCore: true);

        // Act
        await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        // Assert
        // The endpoint span ends before the response is written; the request span only once it is sent, which may be
        // after the client has read it.
        Assert.True(SpinWait.SpinUntil(() => _spans.Any(static span => span.Kind == ActivityKind.Server), TimeSpan.FromSeconds(5)));

        var handle = Assert.Single(_spans, static span => span.DisplayName == "Handle PingEndpoint");
        var request = Assert.Single(_spans, static span => span.Kind == ActivityKind.Server);
        Assert.Equal(request.SpanId, handle.ParentSpanId);
        Assert.Equal(request.TraceId, handle.TraceId);
    }

    [Fact]
    public async Task AddTelemetry_WithExceptionMessagesDisabled_LeavesMessagesOutOfSpans()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry(static options => options.RecordExceptionMessages = false));

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Client.GetAsync("/failing", TestContext.Current.CancellationToken));

        // Assert
        var span = Assert.Single(_spans, static span => span.DisplayName == "Handle FailingEndpoint");
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Null(span.StatusDescription);

        var exception = Assert.Single(span.Events, static e => e.Name == "exception");
        Assert.Contains(exception.Tags, static tag => tag.Key == "exception.type" && Equals(tag.Value, typeof(InvalidOperationException).FullName));
        Assert.DoesNotContain(exception.Tags, static tag => tag.Key == "exception.message");
        Assert.DoesNotContain(exception.Tags, static tag => (tag.Value as string ?? string.Empty).Contains(FailingEndpoint.Message, StringComparison.Ordinal));
        Assert.DoesNotContain(exception.Tags, static tag => (tag.Value as string ?? string.Empty).Contains(FailingEndpoint.InnerMessage, StringComparison.Ordinal));
    }

    [Fact]
    public async Task AddTelemetry_WithExceptionMessagesDisabled_KeepsInnerExceptionsInTheStackTrace()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry(static options => options.RecordExceptionMessages = false));

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Client.GetAsync("/failing", TestContext.Current.CancellationToken));

        // Assert
        var span = Assert.Single(_spans, static span => span.DisplayName == "Handle FailingEndpoint");
        var exception = Assert.Single(span.Events, static e => e.Name == "exception");
        var stackTrace = Assert.IsType<string>(Assert.Single(exception.Tags, static tag => tag.Key == "exception.stacktrace").Value);
        Assert.StartsWith($"{typeof(InvalidOperationException).FullName} ---> {typeof(FormatException).FullName}", stackTrace, StringComparison.Ordinal);
        Assert.Contains(nameof(FailingEndpoint.ParseInput), stackTrace, StringComparison.Ordinal);
        Assert.Contains(nameof(FailingEndpoint.HandleAsync), stackTrace, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddTelemetry_ByDefault_RecordsExceptionMessages()
    {
        // Arrange
        await using var host = await StartAsync(static endpoints => endpoints.AddTelemetry());

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Client.GetAsync("/failing", TestContext.Current.CancellationToken));

        // Assert
        var span = Assert.Single(_spans, static span => span.DisplayName == "Handle FailingEndpoint");
        Assert.Equal(FailingEndpoint.Message, span.StatusDescription);
    }

    // AddTelemetry sets this process-wide; restore the default for the other tests.
    public void Dispose() => EndpointTelemetry.RecordExceptionMessages = true;

    private Task<EndpointTestHost> StartAsync(Action<IArcanicEndpointsBuilder> configureEndpoints, bool aspNetCore = false) =>
        EndpointTestHost.StartAsync(services =>
        {
            configureEndpoints(services.AddArcanicEndpoints().AddEndpoint<PingEndpoint>().AddEndpoint<FailingEndpoint>());

            // The application's own OpenTelemetry setup: providers and exporters only, nothing endpoint-specific.
            services.AddOpenTelemetry()
                .WithTracing(tracing =>
                {
                    tracing.SetSampler(new AlwaysOnSampler()).AddProcessor(new CollectingProcessor(_spans));

                    if (aspNetCore)
                    {
                        tracing.AddAspNetCoreInstrumentation();
                    }
                })
                .WithMetrics(metrics => metrics.AddInMemoryExporter(_metrics, static reader =>
                    reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = Timeout.Infinite));
        });

    private List<string> EndpointSpanNames() =>
        _spans.Where(static span => span.Source.Name == ArcanicEndpointsDiagnostics.ActivitySourceName).Select(static span => span.DisplayName).ToList();

    private List<MetricPoint> ExportedDurationPoints(EndpointTestHost host, Type endpointType)
    {
        host.App.Services.GetRequiredService<MeterProvider>().ForceFlush();

        var points = new List<MetricPoint>();
        foreach (var metric in _metrics.Where(static metric => metric.Name == ArcanicEndpointsDiagnostics.HandleDurationMetricName))
        {
            foreach (ref readonly var point in metric.GetMetricPoints())
            {
                foreach (var tag in point.Tags)
                {
                    if (tag.Key == "arcanic.endpoints.endpoint.type" && Equals(tag.Value, endpointType.FullName))
                    {
                        points.Add(point);
                    }
                }
            }
        }

        return points;
    }

    /// <summary>
    /// Collects every span as it ends, on whichever thread ends it.
    /// </summary>
    private sealed class CollectingProcessor(ConcurrentQueue<Activity> spans) : BaseProcessor<Activity>
    {
        public override void OnEnd(Activity data) => spans.Enqueue(data);
    }
}
