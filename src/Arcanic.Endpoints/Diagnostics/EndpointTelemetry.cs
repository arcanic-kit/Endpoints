using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Diagnostics;

/// <summary>
/// The activity source and meter of Arcanic Endpoints, shared with its add-on packages.
/// </summary>
/// <remarks>
/// Both are static, like the route handlers that use them. Callers check <see cref="IsEnabled"/> (or
/// <see cref="IsTracingEnabled"/>) before doing any instrumentation work, so a request costs nothing extra when nobody listens.
/// </remarks>
internal static class EndpointTelemetry
{
    internal const string EndpointTypeTag = "arcanic.endpoints.endpoint.type";
    internal const string ErrorTypeTag = "error.type";

    // Created without a version, so traces and metrics carry no instrumentation scope version.
    internal static readonly ActivitySource ActivitySource = new(ArcanicEndpointsDiagnostics.ActivitySourceName);

    internal static readonly Meter Meter = new(ArcanicEndpointsDiagnostics.MeterName);

    /// <summary>
    /// Duration of an endpoint call, in seconds. Bucket boundaries suit in-process work, from 100 µs to 10 s.
    /// </summary>
    internal static readonly Histogram<double> HandleDuration = Meter.CreateHistogram(
        ArcanicEndpointsDiagnostics.HandleDurationMetricName,
        unit: "s",
        description: "Duration of endpoint calls: creating the endpoint, HandleAsync and converting its response.",
        tags: null,
        advice: new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = [0.0001, 0.0005, 0.001, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10],
        });

    private static volatile bool _recordExceptionMessages = true;

    /// <summary>
    /// Whether span statuses and exception events include <see cref="Exception.Message"/>, which may contain user
    /// input. Process-wide, like the activity source itself; set through <c>AddTelemetry</c>.
    /// </summary>
    internal static bool RecordExceptionMessages
    {
        get => _recordExceptionMessages;
        set => _recordExceptionMessages = value;
    }

    /// <summary>
    /// <see langword="true"/> when a trace or metric listener is subscribed, so an endpoint call must be instrumented.
    /// </summary>
    internal static bool IsEnabled => ActivitySource.HasListeners() || HandleDuration.Enabled;

    /// <summary>
    /// <see langword="true"/> when a trace listener is subscribed.
    /// </summary>
    internal static bool IsTracingEnabled => ActivitySource.HasListeners();

    /// <summary>
    /// Runs an endpoint call inside its <c>Handle {Endpoint}</c> span and records its duration.
    /// </summary>
    /// <remarks>
    /// The span starts inside this async method, so it is <see cref="Activity.Current"/> while the endpoint runs (the
    /// spans of the endpoint's own work, such as mediator sends, become its children) and the caller's current activity
    /// is unchanged once it completes. Callers only reach this when <see cref="IsEnabled"/> is <see langword="true"/>,
    /// from a separate method, so the closure for <paramref name="handle"/> is never allocated on the untraced path.
    /// </remarks>
    internal static async Task<IResult> TraceHandleAsync<TEndpoint>(Func<Task<IResult>> handle)
    {
        var startTimestamp = Stopwatch.GetTimestamp();
        using var activity = StartHandle<TEndpoint>();

        try
        {
            var result = await handle().ConfigureAwait(false);

            RecordHandleDuration<TEndpoint>(startTimestamp, exception: null);
            return result;
        }
        catch (Exception exception)
        {
            RecordException(activity, exception);
            RecordHandleDuration<TEndpoint>(startTimestamp, exception);
            throw;
        }
    }

    /// <summary>
    /// Marks <paramref name="activity"/> as failed with an <c>error.type</c> tag, and attaches the exception as a span
    /// event. Without <see cref="RecordExceptionMessages"/>, the message is left out of both.
    /// </summary>
    internal static void RecordException(Activity? activity, Exception exception)
    {
        if (activity is null)
        {
            return;
        }

        var recordMessages = RecordExceptionMessages;
        activity.SetStatus(ActivityStatusCode.Error, recordMessages ? exception.Message : null);

        if (!activity.IsAllDataRequested)
        {
            return;
        }

        activity.SetTag(ErrorTypeTag, exception.GetType().FullName);

        if (recordMessages)
        {
            activity.AddException(exception);
        }
        else
        {
            // The standard exception event without exception.message. StackTrace, unlike ToString(), has no message.
            activity.AddEvent(new ActivityEvent("exception", tags: new ActivityTagsCollection
            {
                { "exception.type", exception.GetType().FullName },
                { "exception.stacktrace", exception.StackTrace },
            }));
        }
    }

    /// <summary>
    /// Starts the span of an endpoint call, for example <c>Handle CreateProductEndpoint</c>, or returns
    /// <see langword="null"/> when it is not sampled.
    /// </summary>
    private static Activity? StartHandle<TEndpoint>()
    {
        var activity = ActivitySource.StartActivity(EndpointTypeInfo<TEndpoint>.HandleSpanName, ActivityKind.Internal);

        if (activity is { IsAllDataRequested: true })
        {
            activity.SetTag(EndpointTypeTag, EndpointTypeInfo<TEndpoint>.FullName);
        }

        return activity;
    }

    /// <summary>
    /// Records the duration of an endpoint call, tagged with the endpoint class, and the error type on failure.
    /// </summary>
    private static void RecordHandleDuration<TEndpoint>(long startTimestamp, Exception? exception)
    {
        if (!HandleDuration.Enabled)
        {
            return;
        }

        var tags = new TagList
        {
            { EndpointTypeTag, EndpointTypeInfo<TEndpoint>.FullName },
        };

        if (exception is not null)
        {
            tags.Add(ErrorTypeTag, exception.GetType().FullName);
        }

        HandleDuration.Record(Stopwatch.GetElapsedTime(startTimestamp).TotalSeconds, tags);
    }
}
