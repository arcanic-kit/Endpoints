using Microsoft.AspNetCore.Builder;

namespace Arcanic.Endpoints.Conventions;

/// <summary>
/// Changes every endpoint when it is mapped, for example to add a filter based on its request type.
/// Conventions are registered as singletons and run in registration order, after the endpoint's own definition
/// and before its <see cref="IEndpointDefinition.Configure"/> callback.
/// </summary>
public interface IEndpointConvention
{
    /// <summary>
    /// Applies the convention to an endpoint.
    /// </summary>
    /// <param name="endpoint">Describes the endpoint being mapped.</param>
    /// <param name="builder">The endpoint's route handler builder.</param>
    void Apply(EndpointDescriptor endpoint, RouteHandlerBuilder builder);
}
