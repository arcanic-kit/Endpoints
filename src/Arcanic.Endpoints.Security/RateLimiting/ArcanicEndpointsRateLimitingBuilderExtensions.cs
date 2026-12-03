using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Arcanic.Endpoints.Security.RateLimiting;

/// <summary>
/// Registers per-caller rate limiting on <see cref="IArcanicEndpointsBuilder"/>.
/// </summary>
public static class ArcanicEndpointsRateLimitingBuilderExtensions
{
    /// <summary>
    /// Limits how many requests, and how many writes, each caller can make per window, for every endpoint of the
    /// application. A request over a limit gets a <c>429 Too Many Requests</c>, with a <c>Retry-After</c> header, written
    /// by the response factory (an <c>ApiResponse</c> with the default one).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Add <c>app.UseRateLimiter()</c> to the pipeline, after <c>UseAuthentication</c> so requests are grouped by user,
    /// and before the endpoints. An endpoint opts out with <c>.Configure(builder =&gt; builder.DisableRateLimiting())</c>.
    /// </para>
    /// <para>
    /// This sets the rate limiter's global limiter and rejection response: don't set them in <c>AddRateLimiter</c> as well.
    /// Named policies added with <c>AddRateLimiter</c> still apply to the endpoints that use them.
    /// </para>
    /// </remarks>
    /// <param name="builder">The builder.</param>
    /// <param name="configure">Configures the limits. Calling this method again adds to the configuration.</param>
    /// <returns>The builder.</returns>
    public static IArcanicEndpointsBuilder AddRateLimiting(this IArcanicEndpointsBuilder builder, Action<ArcanicEndpointsRateLimitingOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<ArcanicEndpointsRateLimitingOptions>()
            .Validate(static options => options.RequestLimit > 0, "RequestLimit must be greater than 0.")
            .Validate(static options => options.WriteLimit is null or > 0, "WriteLimit must be greater than 0, or null for no separate write limit.")
            .Validate(static options => options.Window > TimeSpan.Zero, "Window must be greater than zero.")
            .Validate(static options => options.PartitionKey is not null, "PartitionKey must be set.")
            .ValidateOnStart();

        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        builder.Services.AddRateLimiter(static _ => { });
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<RateLimiterOptions>, RateLimiterSetup>());

        return builder;
    }
}
