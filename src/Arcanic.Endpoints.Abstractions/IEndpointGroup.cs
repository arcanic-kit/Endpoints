namespace Arcanic.Endpoints;

/// <summary>
/// A group of endpoints that share a route prefix, OpenAPI tags, authorization and filters.
/// Endpoints join a group with <see cref="IEndpointDefinition.InGroup{TGroup}"/>.
/// </summary>
/// <remarks>
/// Implement <see cref="IEndpointGroup{TParent}"/> to nest a group in another one. A group is mapped once, the first time
/// an endpoint uses it, and only if at least one endpoint does.
/// </remarks>
/// <example>
/// <code>
/// public sealed class ApiV1Group : IEndpointGroup
/// {
///     public static void Configure(IEndpointGroupDefinition group) => group.Prefix("v1");
/// }
/// </code>
/// </example>
public interface IEndpointGroup
{
    /// <summary>
    /// Describes the group: its route prefix and the metadata every endpoint of the group gets.
    /// </summary>
    /// <param name="group">The definition to fill.</param>
    static abstract void Configure(IEndpointGroupDefinition group);
}
