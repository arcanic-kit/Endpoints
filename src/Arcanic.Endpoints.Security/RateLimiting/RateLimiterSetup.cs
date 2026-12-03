using System.Globalization;
using System.Threading.RateLimiting;
using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Arcanic.Endpoints.Security.RateLimiting;

/// <summary>
/// Sets the rate limiter's global limiter from <see cref="ArcanicEndpointsRateLimitingOptions"/>, and writes its
/// <c>429</c> with the registered <see cref="IEndpointResponseFactory"/>, so it has the API's response format.
/// </summary>
internal sealed class RateLimiterSetup(IOptions<ArcanicEndpointsRateLimitingOptions> settings) : IConfigureOptions<RateLimiterOptions>
{
    public void Configure(RateLimiterOptions options)
    {
        var limits = settings.Value;
        var requests = CreateLimiter(limits, limits.RequestLimit, static _ => true);

        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.GlobalLimiter = limits.WriteLimit is { } writeLimit
            ? PartitionedRateLimiter.CreateChained(requests, CreateLimiter(limits, writeLimit, static context => IsWrite(context.Request.Method)))
            : requests;
        options.OnRejected = (context, _) => RejectAsync(context, limits.RejectionMessage);
    }

    private static PartitionedRateLimiter<HttpContext> CreateLimiter(
        ArcanicEndpointsRateLimitingOptions limits, int permitLimit, Func<HttpContext, bool> applies) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context => applies(context)
            ? RateLimitPartition.GetFixedWindowLimiter(limits.PartitionKey(context), _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = limits.Window,
                QueueLimit = 0,
            })
            : RateLimitPartition.GetNoLimiter(string.Empty));

    private static async ValueTask RejectAsync(OnRejectedContext context, string message)
    {
        var httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var factory = httpContext.RequestServices.GetRequiredService<IEndpointResponseFactory>();
        var problem = new EndpointProblem(StatusCodes.Status429TooManyRequests, message);

        await factory.Problem(problem, httpContext).ExecuteAsync(httpContext).ConfigureAwait(false);
    }

    private static bool IsWrite(string method) =>
        HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);
}
