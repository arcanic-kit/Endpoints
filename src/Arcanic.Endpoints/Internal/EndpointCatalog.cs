using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// The endpoint classes to map, in registration order. A single instance lives in the service collection.
/// </summary>
internal sealed class EndpointCatalog
{
    private readonly List<Type> _endpointTypes = [];
    private readonly HashSet<Type> _known = [];

    public IReadOnlyList<Type> EndpointTypes => _endpointTypes;

    /// <summary>
    /// Adds an endpoint class.
    /// </summary>
    /// <returns><see langword="false"/> when the class was already registered.</returns>
    public bool Add(Type endpointType)
    {
        if (!_known.Add(endpointType))
        {
            return false;
        }

        _endpointTypes.Add(endpointType);
        return true;
    }

    public static EndpointCatalog GetOrAdd(IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            // ImplementationInstance throws on keyed descriptors, so they are skipped first.
            if (descriptor.ServiceType == typeof(EndpointCatalog)
                && !descriptor.IsKeyedService
                && descriptor.ImplementationInstance is EndpointCatalog catalog)
            {
                return catalog;
            }
        }

        var created = new EndpointCatalog();
        services.AddSingleton(created);
        return created;
    }
}
