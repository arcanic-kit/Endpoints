namespace Arcanic.Endpoints;

/// <summary>
/// A group of endpoints nested in another group: its prefix is appended to the parent's, and it inherits the parent's
/// tags, authorization and filters.
/// </summary>
/// <typeparam name="TParent">The parent group.</typeparam>
/// <example>
/// <code>
/// public sealed class OrdersGroup : IEndpointGroup&lt;ApiV1Group&gt;
/// {
///     public static void Configure(IEndpointGroupDefinition group) => group.Prefix("orders").Tags("Orders");
/// }
/// </code>
/// </example>
public interface IEndpointGroup<TParent> : IEndpointGroup
    where TParent : IEndpointGroup;
