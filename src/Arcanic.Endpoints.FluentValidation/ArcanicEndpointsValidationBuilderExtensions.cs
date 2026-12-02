using Arcanic.Endpoints.Conventions;
using Arcanic.Endpoints.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arcanic.Endpoints;

/// <summary>
/// Registers <c>Arcanic.FluentValidation</c> support on <see cref="IArcanicEndpointsBuilder"/>.
/// </summary>
public static class ArcanicEndpointsValidationBuilderExtensions
{
    /// <summary>
    /// Validates the request of every endpoint that has a registered <c>IValidator&lt;TRequest&gt;</c>, before the endpoint
    /// runs. An invalid request is answered with the response factory's validation problem (<c>400</c> by default),
    /// and the endpoint isn't called.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <param name="configure">Configures the problem written for an invalid request.</param>
    /// <returns>The builder.</returns>
    /// <remarks>
    /// Validators are registered by <c>Arcanic.FluentValidation</c>, for example with
    /// <c>services.AddArcanicFluentValidation().AddValidatorsFromAssemblyContaining&lt;Program&gt;()</c>, and resolved
    /// from the request's services, with their own lifetime. Endpoints are matched to validators when they are mapped,
    /// so register validators before calling <c>MapArcanicEndpoints</c>.
    /// </remarks>
    public static IArcanicEndpointsBuilder AddValidation(this IArcanicEndpointsBuilder builder, Action<ArcanicEndpointsValidationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<ArcanicEndpointsValidationOptions>();

        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IEndpointConvention, ValidationEndpointConvention>());

        return builder;
    }
}
