using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Health;

/// <summary>
/// Registers health endpoints on <see cref="IArcanicEndpointsBuilder"/>.
/// </summary>
public static class ArcanicEndpointsHealthBuilderExtensions
{
    /// <summary>
    /// Answers <c>GET /health</c> (every registered health check) and <c>GET /alive</c> (only the checks tagged
    /// <c>live</c>) with the checks' overall status, <c>Healthy</c> with <c>200</c> or <c>Unhealthy</c> with <c>503</c>, and
    /// never any detail, for a hosting platform's readiness and liveness probes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The endpoints answer ahead of the whole pipeline, with no call to make on the application: a probe usually
    /// comes with an internal IP address as its host, or none, over plain HTTP and without a token, so host filtering
    /// (<c>AllowedHosts</c>), HTTPS redirection or an authorization fallback policy would otherwise refuse it. They
    /// aren't rate limited, and don't appear in the OpenAPI document.
    /// </para>
    /// <para>
    /// Register the checks themselves with <c>services.AddHealthChecks().AddCheck(...)</c>; tag the ones that only
    /// check the application itself <c>live</c>.
    /// </para>
    /// </remarks>
    /// <param name="builder">The builder.</param>
    /// <param name="configure">Configures the paths and the liveness tag. Calling this method again adds to the configuration.</param>
    /// <returns>The builder.</returns>
    public static IArcanicEndpointsBuilder AddHealthEndpoints(this IArcanicEndpointsBuilder builder, Action<ArcanicEndpointsHealthOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<ArcanicEndpointsHealthOptions>()
            .Validate(static options => IsPath(options.HealthPath), "HealthPath must start with '/'.")
            .Validate(static options => options.AlivePath is null || IsPath(options.AlivePath), "AlivePath must start with '/', or be null for no liveness endpoint.")
            .Validate(static options => !string.IsNullOrWhiteSpace(options.LiveTag), "LiveTag must be set.")
            .ValidateOnStart();

        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        builder.Services.AddHealthChecks();

        if (!builder.Services.Any(static descriptor => descriptor.ServiceType == typeof(IStartupFilter)
            && descriptor.ImplementationType == typeof(HealthEndpointsStartupFilter)))
        {
            builder.Services.Insert(0, ServiceDescriptor.Transient<IStartupFilter, HealthEndpointsStartupFilter>());
        }

        return builder;
    }

    private static bool IsPath(string? path) => path is not null && path.StartsWith('/');
}
