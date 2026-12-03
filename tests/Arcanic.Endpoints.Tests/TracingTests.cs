using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Arcanic.Endpoints.Tests.Data.Traced;
using Arcanic.Endpoints.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Tests;

[Collection(TelemetryCollection.Name)]
public sealed class TracingTests
{
    private const string EndpointTypeTag = "arcanic.endpoints.endpoint.type";
    private const string ErrorTypeTag = "error.type";

    private static Task<EndpointTestHost> StartAsync() =>
        EndpointTestHost.StartAsync(static services => services.AddArcanicEndpoints()
            .AddEndpoint<TracedEndpoint>()
            .AddEndpoint<TracedWithoutRequestEndpoint>()
            .AddEndpoint<FailingTracedEndpoint>()
            .AddEndpoint<UnresolvableTracedEndpoint>()
            .AddEndpoint<GenericTracedEndpoint<int>>()
            .AddEndpoint<AbortedTracedEndpoint>());

    [Fact]
    public async Task Post_WithListener_TracesTheEndpointCall()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/traced", new TracedRequest("value"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var span = telemetry.Span("Handle TracedEndpoint");
        Assert.Equal(ActivityKind.Internal, span.Kind);
        Assert.Equal(ActivityStatusCode.Unset, span.Status);
        Assert.Equal(typeof(TracedEndpoint).FullName, span.GetTagItem(EndpointTypeTag));
        Assert.Null(span.GetTagItem(ErrorTypeTag));
    }

    [Fact]
    public async Task Post_WithListener_TheEndpointSpanIsCurrentWhileTheEndpointRuns()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/traced", new TracedRequest("value"), TestContext.Current.CancellationToken);

        // Assert
        var body = await response.Content.ReadFromJsonAsync<TracedResponse>(TestContext.Current.CancellationToken);
        Assert.Equal("Handle TracedEndpoint", body?.CurrentSpan);
    }

    [Fact]
    public async Task Get_EndpointWithoutRequest_TracesTheEndpointCall()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.GetAsync("/traced/ping", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(typeof(TracedWithoutRequestEndpoint).FullName, telemetry.Span("Handle TracedWithoutRequestEndpoint").GetTagItem(EndpointTypeTag));
    }

    [Fact]
    public async Task Get_GenericEndpoint_NamesTheSpanWithoutGenericArity()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        await host.Client.GetAsync("/traced/generic", TestContext.Current.CancellationToken);

        // Assert
        var span = telemetry.Span("Handle GenericTracedEndpoint");
        Assert.Equal(typeof(GenericTracedEndpoint<>).FullName, span.GetTagItem(EndpointTypeTag));
    }

    [Fact]
    public async Task Get_EndpointThrows_RecordsTheExceptionOnTheSpan()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Client.GetAsync("/traced/failing", TestContext.Current.CancellationToken));

        // Assert
        var span = telemetry.Span("Handle FailingTracedEndpoint");
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Equal(FailingTracedEndpoint.Message, span.StatusDescription);
        Assert.Equal(typeof(InvalidOperationException).FullName, span.GetTagItem(ErrorTypeTag));

        var exception = Assert.Single(span.Events, static e => e.Name == "exception");
        Assert.Contains(exception.Tags, static tag => tag.Key == "exception.message" && Equals(tag.Value, FailingTracedEndpoint.Message));
    }

    [Fact]
    public async Task Get_EndpointCannotBeCreated_RecordsTheFailureOnTheSpan()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Client.GetAsync("/traced/unresolvable", TestContext.Current.CancellationToken));

        // Assert
        var span = telemetry.Span("Handle UnresolvableTracedEndpoint");
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Equal(typeof(InvalidOperationException).FullName, span.GetTagItem(ErrorTypeTag));
    }

    [Fact]
    public async Task Post_WithMeterListener_RecordsTheDuration()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        await host.Client.PostAsJsonAsync("/traced", new TracedRequest("value"), TestContext.Current.CancellationToken);

        // Assert
        var measurement = Assert.Single(telemetry.MeasurementsOf(typeof(TracedEndpoint)));
        Assert.True(measurement.Value > 0);
        Assert.False(measurement.Tags.ContainsKey(ErrorTypeTag));
    }

    [Fact]
    public async Task Get_EndpointThrows_RecordsTheDurationWithTheErrorType()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Client.GetAsync("/traced/failing", TestContext.Current.CancellationToken));

        // Assert
        var measurement = Assert.Single(telemetry.MeasurementsOf(typeof(FailingTracedEndpoint)));
        Assert.Equal(typeof(InvalidOperationException).FullName, measurement.Tags[ErrorTypeTag]);
    }

    [Fact]
    public async Task Get_ClientAbortsTheRequest_DoesNotRecordAnError()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();
        using var abort = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        // Act
        var call = host.Client.GetAsync("/traced/aborted", abort.Token);
        await AbortedTracedEndpoint.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await abort.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);

        // Assert
        // The endpoint ends on the server after the client has given up.
        Assert.True(SpinWait.SpinUntil(() => telemetry.HasSpan("Handle AbortedTracedEndpoint"), TimeSpan.FromSeconds(5)));

        var span = telemetry.Span("Handle AbortedTracedEndpoint");
        Assert.Equal(ActivityStatusCode.Unset, span.Status);
        Assert.Null(span.GetTagItem(ErrorTypeTag));
        Assert.DoesNotContain(span.Events, static e => e.Name == "exception");

        var measurement = Assert.Single(telemetry.MeasurementsOf(typeof(AbortedTracedEndpoint)));
        Assert.False(measurement.Tags.ContainsKey(ErrorTypeTag));
    }

    [Fact]
    public async Task Post_WithoutListener_RecordsNothing()
    {
        // Arrange
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/traced", new TracedRequest("value"), TestContext.Current.CancellationToken);

        // Assert
        var body = await response.Content.ReadFromJsonAsync<TracedResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual("Handle TracedEndpoint", body?.CurrentSpan);
    }
}
