namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Messages of the trimming and Native AOT annotations, shown to applications that publish trimmed or with Native AOT.
/// </summary>
internal static class TrimmingMessages
{
    public const string Mapping =
        "Arcanic Endpoints maps endpoints through reflection over the endpoint, request and response types, whose members trimming may remove.";

    public const string DynamicCode =
        "Arcanic Endpoints instantiates generic methods for each endpoint at runtime, which Native AOT doesn't support.";

    public const string Scanning =
        "Assembly scanning finds endpoint classes through reflection, so the trimmer can't tell which classes are used.";
}
