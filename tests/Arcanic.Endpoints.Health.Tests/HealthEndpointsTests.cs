using System.Net;
using Arcanic.Endpoints.TestSupport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Arcanic.Endpoints.Health.Tests;

public sealed class HealthEndpointsTests
{
    private static Task<EndpointTestHost> StartAsync(Action<IHealthChecksBuilder> addChecks, Action<ArcanicEndpointsHealthOptions>? configure = null) =>
        EndpointTestHost.StartAsync(
            services =>
            {
                addChecks(services.AddHealthChecks());
                services.AddArcanicEndpoints().AddHealthEndpoints(configure);
            },
            static app =>
            {
                // Refuses every request that reaches the pipeline, as host filtering or an authorization fallback
                // policy would refuse a probe: the health endpoints must answer before it.
                app.Use(static (HttpContext context, RequestDelegate _) =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                });
                app.MapArcanicEndpoints();
            });

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(EndpointTestHost host, string path)
    {
        var response = await host.Client.GetAsync(path, TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Health_HealthyChecks_ReturnsHealthyAheadOfThePipeline()
    {
        // Arrange
        await using var host = await StartAsync(static checks => checks.AddCheck("database", static () => HealthCheckResult.Healthy()));

        // Act
        var health = await GetAsync(host, "/health");

        // Assert
        Assert.Equal((HttpStatusCode.OK, "Healthy"), health);
    }

    [Fact]
    public async Task Health_UnhealthyCheck_ReturnsServiceUnavailableWithoutDetail()
    {
        // Arrange
        await using var host = await StartAsync(static checks =>
            checks.AddCheck("database", static () => HealthCheckResult.Unhealthy("Connection refused to db:5432.")));

        // Act
        var health = await GetAsync(host, "/health");

        // Assert
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "Unhealthy"), health);
    }

    [Fact]
    public async Task Alive_RunsOnlyTheLiveChecks()
    {
        // Arrange: the database is down, the application itself is fine
        await using var host = await StartAsync(static checks => checks
            .AddCheck("database", static () => HealthCheckResult.Unhealthy())
            .AddCheck("self", static () => HealthCheckResult.Healthy(), tags: ["live"]));

        // Act
        var alive = await GetAsync(host, "/alive");
        var health = await GetAsync(host, "/health");

        // Assert
        Assert.Equal((HttpStatusCode.OK, "Healthy"), alive);
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "Unhealthy"), health);
    }

    [Fact]
    public async Task Health_CustomPathsWithoutLiveness_AnswersOnlyTheConfiguredPath()
    {
        // Arrange
        await using var host = await StartAsync(
            static checks => checks.AddCheck("self", static () => HealthCheckResult.Healthy(), tags: ["ready"]),
            static options =>
            {
                options.HealthPath = "/healthz";
                options.AlivePath = null;
            });

        // Act
        var healthz = await GetAsync(host, "/healthz");
        var health = await GetAsync(host, "/health");
        var alive = await GetAsync(host, "/alive");

        // Assert
        Assert.Equal((HttpStatusCode.OK, "Healthy"), healthz);
        Assert.Equal(HttpStatusCode.Unauthorized, health.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, alive.Status);
    }

    [Fact]
    public async Task Alive_CustomLiveTag_RunsTheChecksWithThatTag()
    {
        // Arrange
        await using var host = await StartAsync(
            static checks => checks
                .AddCheck("self", static () => HealthCheckResult.Unhealthy(), tags: ["liveness"])
                .AddCheck("database", static () => HealthCheckResult.Healthy(), tags: ["live"]),
            static options => options.LiveTag = "liveness");

        // Act
        var alive = await GetAsync(host, "/alive");

        // Assert
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "Unhealthy"), alive);
    }

    [Fact]
    public async Task StartAsync_PathWithoutLeadingSlash_ThrowsOptionsValidationException()
    {
        // Act
        var exception = await Record.ExceptionAsync(() => StartAsync(static _ => { }, static options => options.HealthPath = "health"));

        // Assert
        Assert.IsType<OptionsValidationException>(exception);
    }

    [Fact]
    public void AddHealthEndpoints_CalledTwice_RegistersTheStartupFilterOnceAndFirst()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IStartupFilter, OtherStartupFilter>();

        // Act
        services.AddArcanicEndpoints().AddHealthEndpoints().AddHealthEndpoints();

        // Assert
        var filters = services.Where(static descriptor => descriptor.ServiceType == typeof(IStartupFilter)).ToList();
        Assert.Equal(2, filters.Count);
        Assert.NotEqual(typeof(OtherStartupFilter), filters[0].ImplementationType);
    }

    private sealed class OtherStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => next;
    }
}
