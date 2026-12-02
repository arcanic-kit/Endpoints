using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Collects what an endpoint's static <c>Configure</c> declares, then applies it to the mapped endpoint.
/// </summary>
internal sealed class EndpointDefinition(Type endpointType) : IEndpointDefinition
{
    private readonly List<string> _tags = [];
    private readonly List<int> _problemStatusCodes = [];
    private readonly List<Func<IServiceProvider, bool>> _conditions = [];
    private readonly List<Action<RouteHandlerBuilder>> _customizations = [];
    private string? _name;
    private string? _summary;
    private string? _description;
    private bool _allowAnonymous;
    private string[]? _policyNames;

    public string? RoutePattern { get; private set; }

    public string[] RouteMethods { get; private set; } = [];

    public Type? GroupType { get; private set; }

    public RequestSource? Source { get; private set; }

    public IReadOnlyList<int> ProblemStatusCodes => _problemStatusCodes;

    public IEndpointDefinition Get(string pattern = "") => Methods(pattern, HttpMethods.Get);

    public IEndpointDefinition Post(string pattern = "") => Methods(pattern, HttpMethods.Post);

    public IEndpointDefinition Put(string pattern = "") => Methods(pattern, HttpMethods.Put);

    public IEndpointDefinition Patch(string pattern = "") => Methods(pattern, HttpMethods.Patch);

    public IEndpointDefinition Delete(string pattern = "") => Methods(pattern, HttpMethods.Delete);

    public IEndpointDefinition Methods(string pattern, params string[] httpMethods)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(httpMethods);

        if (httpMethods.Length == 0)
        {
            throw new ArgumentException("At least one HTTP method is required.", nameof(httpMethods));
        }

        if (RoutePattern is not null)
        {
            throw new InvalidOperationException(
                $"'{endpointType.FullName}' declares its route twice. Call one of Get, Post, Put, Patch, Delete or Methods once; use Methods(pattern, \"GET\", \"HEAD\") for several HTTP methods.");
        }

        RoutePattern = pattern;
        RouteMethods = httpMethods;
        return this;
    }

    public IEndpointDefinition InGroup<TGroup>()
        where TGroup : IEndpointGroup
    {
        GroupType = typeof(TGroup);
        return this;
    }

    public IEndpointDefinition BindFrom(RequestSource source)
    {
        if (!Enum.IsDefined(source))
        {
            throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown request source.");
        }

        Source = source;
        return this;
    }

    public IEndpointDefinition Name(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _name = name;
        return this;
    }

    public IEndpointDefinition Summary(string summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        _summary = summary;
        return this;
    }

    public IEndpointDefinition Description(string description)
    {
        ArgumentNullException.ThrowIfNull(description);

        _description = description;
        return this;
    }

    public IEndpointDefinition Tags(params string[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);

        _tags.AddRange(tags);
        return this;
    }

    public IEndpointDefinition AllowAnonymous()
    {
        _allowAnonymous = true;
        return this;
    }

    public IEndpointDefinition RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);

        _policyNames = [.. _policyNames ?? [], .. policyNames];
        return this;
    }

    public IEndpointDefinition ProducesProblem(params int[] statusCodes)
    {
        ArgumentNullException.ThrowIfNull(statusCodes);

        _problemStatusCodes.AddRange(statusCodes);
        return this;
    }

    public IEndpointDefinition MapWhen(Func<IServiceProvider, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        _conditions.Add(predicate);
        return this;
    }

    public IEndpointDefinition Configure(Action<RouteHandlerBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        _customizations.Add(configure);
        return this;
    }

    /// <summary>
    /// Checks that the endpoint declared a route.
    /// </summary>
    public void EnsureRouted()
    {
        if (RoutePattern is null)
        {
            throw new InvalidOperationException(
                $"'{endpointType.FullName}' declares no route. Call Get, Post, Put, Patch, Delete or Methods in its static Configure method.");
        }
    }

    public bool ShouldMap(IServiceProvider services) => _conditions.TrueForAll(condition => condition(services));

    /// <summary>
    /// Applies the name, OpenAPI information and authorization.
    /// </summary>
    public void ApplyMetadata(RouteHandlerBuilder builder)
    {
        if (_name is not null)
        {
            builder.WithName(_name);
        }

        if (_summary is not null)
        {
            builder.WithSummary(_summary);
        }

        if (_description is not null)
        {
            builder.WithDescription(_description);
        }

        if (_tags.Count > 0)
        {
            builder.WithTags([.. _tags]);
        }

        if (_policyNames is not null)
        {
            builder.RequireAuthorization(_policyNames);
        }

        if (_allowAnonymous)
        {
            builder.AllowAnonymous();
        }
    }

    /// <summary>
    /// Runs the endpoint's own <see cref="Configure"/> callbacks, last.
    /// </summary>
    public void ApplyCustomizations(RouteHandlerBuilder builder)
    {
        foreach (var customization in _customizations)
        {
            customization(builder);
        }
    }
}
