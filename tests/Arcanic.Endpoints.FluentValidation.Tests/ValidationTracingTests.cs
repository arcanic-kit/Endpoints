using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Arcanic.Endpoints.FluentValidation.Tests.Data.Traced;
using Arcanic.Endpoints.TestSupport;
using Arcanic.FluentValidation;

namespace Arcanic.Endpoints.FluentValidation.Tests;

[Collection(TelemetryCollection.Name)]
public sealed class ValidationTracingTests
{
    private static Task<EndpointTestHost> StartAsync() =>
        EndpointTestHost.StartAsync(static services =>
        {
            services.AddArcanicFluentValidation()
                .AddValidator<TracedSignupRequest, TracedSignupRequestValidator>()
                .AddValidator<TracedBrokenRequest, ThrowingTracedValidator>();
            services.AddArcanicEndpoints()
                .AddEndpoint<TracedSignupEndpoint>()
                .AddEndpoint<TracedBrokenEndpoint>()
                .AddValidation();
        });

    [Fact]
    public async Task Post_ValidRequest_TracesTheValidationBeforeTheEndpoint()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/traced/signups", new TracedSignupRequest("ada@example.com"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var validate = telemetry.Span("Validate TracedSignupRequest");
        Assert.Equal(ActivityKind.Internal, validate.Kind);
        Assert.Equal(ActivityStatusCode.Unset, validate.Status);
        Assert.Equal(typeof(TracedSignupRequest).FullName, validate.GetTagItem("arcanic.endpoints.request.type"));
        Assert.Equal(typeof(TracedSignupRequestValidator).FullName, validate.GetTagItem("arcanic.endpoints.validator.type"));
        Assert.Equal(true, validate.GetTagItem("arcanic.endpoints.validation.valid"));
        Assert.Equal(0, validate.GetTagItem("arcanic.endpoints.validation.error_count"));

        // The validation span ends before the endpoint runs: the two are siblings.
        var handle = telemetry.Span("Handle TracedSignupEndpoint");
        Assert.NotEqual(validate.SpanId, handle.ParentSpanId);
        Assert.Equal(validate.ParentSpanId, handle.ParentSpanId);
        Assert.NotEqual("Validate TracedSignupRequest", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Post_InvalidRequest_TagsTheValidationSpanWithoutCallingTheEndpoint()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        var response = await host.Client.PostAsJsonAsync("/traced/signups", new TracedSignupRequest(""), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var validate = telemetry.Span("Validate TracedSignupRequest");
        Assert.Equal(ActivityStatusCode.Unset, validate.Status);
        Assert.Equal(false, validate.GetTagItem("arcanic.endpoints.validation.valid"));
        Assert.Equal(1, validate.GetTagItem("arcanic.endpoints.validation.error_count"));
        Assert.False(telemetry.HasSpan("Handle TracedSignupEndpoint"));
    }

    [Fact]
    public async Task Post_ValidatorThrows_RecordsTheExceptionOnTheValidationSpan()
    {
        // Arrange
        using var telemetry = new TelemetryCollector();
        await using var host = await StartAsync();

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            host.Client.PostAsJsonAsync("/traced/broken", new TracedBrokenRequest("value"), TestContext.Current.CancellationToken));

        // Assert
        var validate = telemetry.Span("Validate TracedBrokenRequest");
        Assert.Equal(ActivityStatusCode.Error, validate.Status);
        Assert.Equal(typeof(InvalidOperationException).FullName, validate.GetTagItem("error.type"));
        Assert.Single(validate.Events, static e => e.Name == "exception");
        Assert.False(telemetry.HasSpan("Handle TracedBrokenEndpoint"));
    }
}
