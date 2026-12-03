using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Maps endpoint groups on demand, parents first, each one once.
/// </summary>
[RequiresUnreferencedCode(TrimmingMessages.Mapping)]
[RequiresDynamicCode(TrimmingMessages.DynamicCode)]
internal sealed class EndpointGroupTree(IEndpointRouteBuilder root)
{
    private readonly Dictionary<Type, RouteGroupBuilder> _groups = [];
    private readonly HashSet<Type> _inProgress = [];

    /// <summary>
    /// Gets the route builder of a group, or the root when <paramref name="groupType"/> is <see langword="null"/>.
    /// </summary>
    public IEndpointRouteBuilder Resolve(Type? groupType) => groupType is null ? root : GetOrMap(groupType);

    private RouteGroupBuilder GetOrMap(Type groupType)
    {
        if (_groups.TryGetValue(groupType, out var mapped))
        {
            return mapped;
        }

        if (!_inProgress.Add(groupType))
        {
            throw new InvalidOperationException(
                $"Endpoint group '{groupType.FullName}' is its own ancestor. Check the TParent of IEndpointGroup<TParent> along its parent chain.");
        }

        var parentType = ParentOf(groupType);
        var parent = parentType is null ? root : GetOrMap(parentType);

        var definition = new EndpointGroupDefinition();
        StaticConfiguration.ConfigureGroup(groupType, definition);

        var group = parent.MapGroup(definition.RoutePrefix);
        definition.Apply(group);

        _inProgress.Remove(groupType);
        _groups[groupType] = group;
        return group;
    }

    private static Type? ParentOf(Type groupType)
    {
        var parents = groupType
            .GetInterfaces()
            .Where(static type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEndpointGroup<>))
            .Select(static type => type.GetGenericArguments()[0])
            .ToArray();

        return parents.Length switch
        {
            0 => null,
            1 => parents[0],
            _ => throw new InvalidOperationException(
                $"Endpoint group '{groupType.FullName}' has several parents ({string.Join(", ", parents.Select(static type => type.Name))}). Implement IEndpointGroup<TParent> once."),
        };
    }
}
