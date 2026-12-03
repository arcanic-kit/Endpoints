namespace Arcanic.Endpoints.Diagnostics;

/// <summary>
/// Type names as they appear in span names and attributes.
/// </summary>
/// <remarks>A copy of Arcanic.Mediator's <c>TypeNames</c>: keep both in sync (see <see cref="EndpointTelemetry"/>).</remarks>
internal static class TypeNames
{
    /// <summary>
    /// The type name without generic arity, for span names: <c>CrudEndpoint`1</c> becomes <c>CrudEndpoint</c>.
    /// </summary>
    public static string GetDisplayName(Type type)
    {
        var tick = type.Name.IndexOf('`', StringComparison.Ordinal);

        return tick >= 0 ? type.Name[..tick] : type.Name;
    }

    /// <summary>
    /// The full type name, for attributes. For a closed generic, that of its definition
    /// (<c>Namespace.CrudEndpoint`1</c>): the closed name embeds assembly-qualified type arguments.
    /// </summary>
    public static string GetFullName(Type type) =>
        (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName ?? type.Name;
}
