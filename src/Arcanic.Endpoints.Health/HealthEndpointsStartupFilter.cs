using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Arcanic.Endpoints.Health;

/// <summary>
/// Answers the health endpoints first, ahead of the rest of the pipeline: host filtering, HTTPS redirection,
/// authentication and authorization never see a health probe.
/// </summary>
/// <remarks>
/// Startup filters wrap the pipeline in the order they're registered, and the host registers host filtering's before
/// any of the application's services, so this filter is inserted first (<c>AddHealthEndpoints</c>) to run ahead of it.
/// </remarks>
internal sealed class HealthEndpointsStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        var options = app.ApplicationServices.GetRequiredService<IOptions<ArcanicEndpointsHealthOptions>>().Value;

        app.UseHealthChecks(options.HealthPath);

        if (options.AlivePath is { } alivePath)
        {
            var liveTag = options.LiveTag;
            app.UseHealthChecks(alivePath, new HealthCheckOptions { Predicate = check => check.Tags.Contains(liveTag) });
        }

        next(app);
    };
}
