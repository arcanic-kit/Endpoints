using System.Net;
using System.Security.Claims;
using Arcanic.Endpoints.Security.RateLimiting;
using Arcanic.Endpoints.Security.Tests.Data;
using Arcanic.Endpoints.TestSupport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Arcanic.Endpoints.Security.Tests;

public sealed class RateLimitingTests
{
    private const string OrderPath = "/v1/orders/0b0f6a52-8f0e-4f0a-9d63-3a6f8e0d4c11";

    private static Task<EndpointTestHost> StartAsync(Action<ArcanicEndpointsRateLimitingOptions>? configure = null) =>
        EndpointTestHost.StartAsync(
            services => services.AddArcanicEndpoints()
                .AddEndpoint<GetOrderEndpoint>()
                .AddEndpoint<CreateOrderEndpoint>()
                .AddRateLimiting(configure),
            static app =>
            {
                // Stands in for authentication: an X-User header signs the request in as that user.
                app.Use(static (HttpContext context, RequestDelegate next) =>
                {
                    if (context.Request.Headers.TryGetValue("X-User", out var user))
                    {
                        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.ToString())], "Test"));
                    }

                    return next(context);
                });
                app.UseRateLimiter();
                app.MapArcanicEndpoints();
            });

    private static Task<HttpResponseMessage> GetAsync(EndpointTestHost host, string? user = null) =>
        SendAsync(host, new HttpRequestMessage(HttpMethod.Get, OrderPath), user);

    private static Task<HttpResponseMessage> PostAsync(EndpointTestHost host, string? user = null) =>
        SendAsync(host, new HttpRequestMessage(HttpMethod.Post, "/v1/orders") { Content = JsonContent.Create(new CreateOrderRequest("book", 1)) }, user);

    private static Task<HttpResponseMessage> SendAsync(EndpointTestHost host, HttpRequestMessage request, string? user)
    {
        if (user is not null)
        {
            request.Headers.Add("X-User", user);
        }

        return host.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Get_OverTheRequestLimit_ReturnsTooManyRequestsEnvelopeWithRetryAfter()
    {
        // Arrange
        await using var host = await StartAsync(static options => options.RequestLimit = 2);

        // Act
        await GetAsync(host);
        var allowed = await GetAsync(host);
        var rejected = await GetAsync(host);

        // Assert
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);

        var envelope = await rejected.ReadEnvelopeAsync<object>();
        Assert.False(envelope.IsSuccess);
        Assert.Equal("Too many requests. Please try again later.", envelope.Message);
    }

    [Fact]
    public async Task Post_OverTheWriteLimit_ReturnsTooManyRequestsWhileReadsStillPass()
    {
        // Arrange
        await using var host = await StartAsync(static options =>
        {
            options.RequestLimit = 10;
            options.WriteLimit = 1;
        });

        // Act
        var firstWrite = await PostAsync(host);
        var secondWrite = await PostAsync(host);
        var read = await GetAsync(host);

        // Assert
        Assert.Equal(HttpStatusCode.OK, firstWrite.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondWrite.StatusCode);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task Post_WithoutWriteLimit_CountsOnlyTowardsTheRequestLimit()
    {
        // Arrange
        await using var host = await StartAsync(static options =>
        {
            options.RequestLimit = 3;
            options.WriteLimit = null;
        });

        // Act
        var responses = new[] { await PostAsync(host), await PostAsync(host), await PostAsync(host), await PostAsync(host) };

        // Assert
        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests],
            responses.Select(static response => response.StatusCode));
    }

    [Fact]
    public async Task Get_DifferentUsers_HaveTheirOwnLimits()
    {
        // Arrange
        await using var host = await StartAsync(static options => options.RequestLimit = 1);

        // Act
        var ada = await GetAsync(host, "ada");
        var adaAgain = await GetAsync(host, "ada");
        var grace = await GetAsync(host, "grace");

        // Assert
        Assert.Equal(HttpStatusCode.OK, ada.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, adaAgain.StatusCode);
        Assert.Equal(HttpStatusCode.OK, grace.StatusCode);
    }

    [Fact]
    public async Task Get_CustomPartitionKeyAndMessage_AreUsed()
    {
        // Arrange: one shared limit for everyone
        await using var host = await StartAsync(static options =>
        {
            options.RequestLimit = 1;
            options.PartitionKey = static _ => "everyone";
            options.RejectionMessage = "Slow down.";
        });

        // Act
        await GetAsync(host, "ada");
        var grace = await GetAsync(host, "grace");

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, grace.StatusCode);
        Assert.Equal("Slow down.", (await grace.ReadEnvelopeAsync<object>()).Message);
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(10, 0)]
    public async Task StartAsync_InvalidLimits_ThrowsOptionsValidationException(int requestLimit, int writeLimit)
    {
        // Act
        var exception = await Record.ExceptionAsync(() => StartAsync(options =>
        {
            options.RequestLimit = requestLimit;
            options.WriteLimit = writeLimit;
        }));

        // Assert
        Assert.IsType<OptionsValidationException>(exception);
    }

    [Fact]
    public void DefaultPartitionKey_User_IsTheUserIdOrElseTheIpAddress()
    {
        // Arrange
        var signedIn = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "ada")], "Test")) };
        var anonymous = new DefaultHttpContext();
        anonymous.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.7");

        // Act
        var userKey = ArcanicEndpointsRateLimitingOptions.DefaultPartitionKey(signedIn);
        var ipKey = ArcanicEndpointsRateLimitingOptions.DefaultPartitionKey(anonymous);

        // Assert
        Assert.Equal("user:ada", userKey);
        Assert.Equal("ip:203.0.113.7", ipKey);
    }
}
