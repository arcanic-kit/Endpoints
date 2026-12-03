using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Security.RateLimiting;

/// <summary>
/// Configures the per-caller rate limits added by <c>AddRateLimiting</c>.
/// </summary>
/// <remarks>
/// Every request counts towards <see cref="RequestLimit"/>, and a write (<c>POST</c>, <c>PUT</c>, <c>PATCH</c> or
/// <c>DELETE</c>) also towards <see cref="WriteLimit"/>, both per <see cref="Window"/> and per caller
/// (<see cref="PartitionKey"/>). A request over either limit is answered with <c>429 Too Many Requests</c>.
/// </remarks>
public class ArcanicEndpointsRateLimitingOptions
{
    /// <summary>
    /// Gets or sets how many requests a caller can make in each <see cref="Window"/>. Defaults to <c>300</c>.
    /// </summary>
    public int RequestLimit { get; set; } = 300;

    /// <summary>
    /// Gets or sets how many writes (<c>POST</c>, <c>PUT</c>, <c>PATCH</c> and <c>DELETE</c> requests) a caller can make
    /// in each <see cref="Window"/>, on top of <see cref="RequestLimit"/>, or <see langword="null"/> for no separate
    /// limit. Defaults to <c>60</c>.
    /// </summary>
    public int? WriteLimit { get; set; } = 60;

    /// <summary>
    /// Gets or sets the fixed window the limits apply to. Defaults to one minute.
    /// </summary>
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets how requests are grouped: requests with the same key share the limits. Defaults to
    /// <see cref="DefaultPartitionKey"/>.
    /// </summary>
    public Func<HttpContext, string> PartitionKey { get; set; } = DefaultPartitionKey;

    /// <summary>
    /// Gets or sets the message of the <c>429</c> response. Defaults to <c>Too many requests. Please try again later.</c>
    /// </summary>
    public string RejectionMessage { get; set; } = "Too many requests. Please try again later.";

    /// <summary>
    /// Groups requests by caller: the authenticated user's id (the <see cref="ClaimTypes.NameIdentifier"/> claim, or
    /// <c>sub</c>), or the client's IP address for anonymous requests.
    /// </summary>
    /// <remarks>
    /// Keying on the user rather than the IP address means a spoofed <c>X-Forwarded-For</c> header can't get an
    /// authenticated caller around the limits. It needs <c>UseRateLimiter</c> after <c>UseAuthentication</c>, so the
    /// user is known.
    /// </remarks>
    /// <param name="context">The current HTTP context.</param>
    /// <returns><c>user:{id}</c> or <c>ip:{address}</c>.</returns>
    public static string DefaultPartitionKey(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? context.User.FindFirst("sub")?.Value;

        return userId is not null ? $"user:{userId}" : $"ip:{context.Connection.RemoteIpAddress}";
    }
}
