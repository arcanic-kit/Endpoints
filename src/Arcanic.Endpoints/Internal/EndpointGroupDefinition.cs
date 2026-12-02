using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Collects what a group's static <c>Configure</c> declares, then applies it to the mapped route group.
/// </summary>
internal sealed class EndpointGroupDefinition : IEndpointGroupDefinition
{
    private readonly List<string> _tags = [];
    private readonly List<Action<RouteGroupBuilder>> _customizations = [];
    private bool _allowAnonymous;
    private string[]? _policyNames;

    public string RoutePrefix { get; private set; } = string.Empty;

    public IEndpointGroupDefinition Prefix(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        RoutePrefix = prefix;
        return this;
    }

    public IEndpointGroupDefinition Tags(params string[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);

        _tags.AddRange(tags);
        return this;
    }

    public IEndpointGroupDefinition AllowAnonymous()
    {
        _allowAnonymous = true;
        return this;
    }

    public IEndpointGroupDefinition RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);

        _policyNames = [.. _policyNames ?? [], .. policyNames];
        return this;
    }

    public IEndpointGroupDefinition Configure(Action<RouteGroupBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        _customizations.Add(configure);
        return this;
    }

    public void Apply(RouteGroupBuilder group)
    {
        if (_tags.Count > 0)
        {
            group.WithTags([.. _tags]);
        }

        if (_policyNames is not null)
        {
            group.RequireAuthorization(_policyNames);
        }

        if (_allowAnonymous)
        {
            group.AllowAnonymous();
        }

        foreach (var customization in _customizations)
        {
            customization(group);
        }
    }
}
