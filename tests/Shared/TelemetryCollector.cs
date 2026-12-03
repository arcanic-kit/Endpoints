using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Arcanic.Endpoints.Diagnostics;

namespace Arcanic.Endpoints.TestSupport;

/// <summary>
/// Collects the spans and endpoint-duration measurements Arcanic Endpoints emits while it is alive.
/// </summary>
/// <remarks>
/// The library's activity source and meter are static, so a listener sees every call of the process. Test classes that
/// use this collector belong to <see cref="TelemetryCollection"/>, which runs on its own; they still call endpoints no
/// other test uses, and look up their spans and measurements by name or endpoint type.
/// </remarks>
public sealed class TelemetryCollector : IDisposable
{
    private const string EndpointTypeTag = "arcanic.endpoints.endpoint.type";

    private readonly ActivityListener _activityListener;
    private readonly MeterListener _meterListener;
    private readonly ConcurrentQueue<Activity> _activities = new();
    private readonly ConcurrentQueue<HandleMeasurement> _measurements = new();

    public TelemetryCollector()
    {
        _activityListener = new ActivityListener
        {
            ShouldListenTo = static source => source.Name == ArcanicEndpointsDiagnostics.ActivitySourceName,
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _activities.Enqueue,
        };
        ActivitySource.AddActivityListener(_activityListener);

        _meterListener = new MeterListener
        {
            InstrumentPublished = static (instrument, listener) =>
            {
                if (instrument.Meter.Name == ArcanicEndpointsDiagnostics.MeterName
                    && instrument.Name == ArcanicEndpointsDiagnostics.HandleDurationMetricName)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        _meterListener.SetMeasurementEventCallback<double>((_, value, tags, _) =>
        {
            var tagDictionary = new Dictionary<string, object?>();
            foreach (var tag in tags)
            {
                tagDictionary[tag.Key] = tag.Value;
            }

            _measurements.Enqueue(new HandleMeasurement(value, tagDictionary));
        });
        _meterListener.Start();
    }

    /// <summary>Spans that stopped while the collector was alive, in the order they stopped.</summary>
    public IReadOnlyList<Activity> Activities => _activities.ToList();

    /// <summary>The single span named <paramref name="name"/>.</summary>
    public Activity Span(string name) => Activities.Single(activity => activity.DisplayName == name);

    /// <summary>Whether a span named <paramref name="name"/> stopped.</summary>
    public bool HasSpan(string name) => Activities.Any(activity => activity.DisplayName == name);

    /// <summary>Endpoint-duration measurements of an endpoint class.</summary>
    public IReadOnlyList<HandleMeasurement> MeasurementsOf(Type endpointType) =>
        _measurements.Where(measurement => Equals(measurement.Tags.GetValueOrDefault(EndpointTypeTag), endpointType.FullName)).ToList();

    public void Dispose()
    {
        _activityListener.Dispose();
        _meterListener.Dispose();
    }

    public sealed record HandleMeasurement(double Value, IReadOnlyDictionary<string, object?> Tags);
}
