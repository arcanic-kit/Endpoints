namespace Arcanic.Endpoints.Diagnostics;

/// <summary>
/// Telemetry strings for an endpoint class, computed once per class so a request never allocates them.
/// </summary>
/// <typeparam name="TEndpoint">The endpoint class.</typeparam>
internal static class EndpointTypeInfo<TEndpoint>
{
    /// <summary>The full name of the endpoint class, used as the <c>arcanic.endpoints.endpoint.type</c> tag.</summary>
    public static readonly string FullName = TypeNames.GetFullName(typeof(TEndpoint));

    /// <summary>The span name, for example <c>Handle CreateProductEndpoint</c>.</summary>
    public static readonly string HandleSpanName = "Handle " + TypeNames.GetDisplayName(typeof(TEndpoint));
}
