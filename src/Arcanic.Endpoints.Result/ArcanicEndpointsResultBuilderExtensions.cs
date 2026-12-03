using Arcanic.Endpoints.ResultMapping;
using Arcanic.Endpoints.Responses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arcanic.Endpoints;

/// <summary>
/// Registers <c>Arcanic.Result</c> support on <see cref="IArcanicEndpointsBuilder"/>.
/// </summary>
public static class ArcanicEndpointsResultBuilderExtensions
{
    /// <summary>
    /// Lets endpoints return <c>Result</c> or <c>Result&lt;T&gt;</c>. A successful <c>Result&lt;T&gt;</c> is written with
    /// <see cref="IEndpointResponseFactory.Ok{TValue}"/>, a successful <c>Result</c> with
    /// <see cref="IEndpointResponseFactory.NoContent"/>, and a failure with <see cref="IEndpointResponseFactory.Problem"/>.
    /// </summary>
    /// <remarks>
    /// With the default response factory, each is an <see cref="ApiResponse{TData}"/>: a success carries the value in
    /// <c>data</c> (none for <c>Result</c>), with <c>200 OK</c>; a failure has its first error type's status code
    /// (<see cref="ArcanicEndpointsResultOptions.StatusCodes"/>), that error type as the message, for example
    /// <c>NotFound</c>, and the description of each error in <c>errors</c>.
    /// </remarks>
    /// <param name="builder">The builder.</param>
    /// <param name="configure">Configures the mapping, for example the status code of each error type.
    /// Calling this method again adds to the configuration.</param>
    /// <returns>The builder.</returns>
    public static IArcanicEndpointsBuilder AddResultMapping(this IArcanicEndpointsBuilder builder, Action<ArcanicEndpointsResultOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<ArcanicEndpointsResultOptions>();

        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        builder.Services.TryAddSingleton<ResultProblemMapper>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IEndpointResponseConverter, ResultResponseConverter>());

        return builder;
    }
}
