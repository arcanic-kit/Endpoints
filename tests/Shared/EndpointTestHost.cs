using System.Text.Json;
using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.TestSupport;

/// <summary>
/// A web application running on an in-memory test server, to call endpoints over HTTP and inspect their metadata.
/// </summary>
public sealed class EndpointTestHost : IAsyncDisposable
{
    private EndpointTestHost(WebApplication app)
    {
        App = app;
        Client = app.GetTestClient();
    }

    public WebApplication App { get; }

    public HttpClient Client { get; }

    /// <summary>
    /// Gets every route endpoint the application mapped.
    /// </summary>
    public IReadOnlyList<RouteEndpoint> Endpoints =>
        ((IEndpointRouteBuilder)App).DataSources.SelectMany(static source => source.Endpoints).OfType<RouteEndpoint>().ToArray();

    /// <summary>
    /// Starts an application. By default it maps the registered endpoints with <c>MapArcanicEndpoints</c>.
    /// </summary>
    public static async Task<EndpointTestHost> StartAsync(Action<IServiceCollection> configureServices, Action<WebApplication>? configureApp = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        configureServices(builder.Services);

        var app = builder.Build();
        (configureApp ?? (static application => application.MapArcanicEndpoints())).Invoke(app);

        await app.StartAsync(TestContext.Current.CancellationToken);
        return new EndpointTestHost(app);
    }

    /// <summary>
    /// Gets the endpoint mapped to a route pattern, for example <c>/v1/orders/{id}</c>. Leading and trailing slashes are ignored.
    /// </summary>
    public RouteEndpoint EndpointAt(string pattern) =>
        Endpoints.Single(endpoint => Normalize(endpoint.RoutePattern.RawText) == Normalize(pattern));

    private static string Normalize(string? pattern) => "/" + (pattern ?? string.Empty).Trim('/');

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await App.DisposeAsync();
    }
}

/// <summary>
/// Reads JSON response bodies.
/// </summary>
public static class HttpResponseMessageExtensions
{
    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(content);
        return document.RootElement.Clone();
    }

    /// <summary>
    /// Reads the <see cref="ApiResponse{TData}"/> envelope the default response factory writes.
    /// </summary>
    public static async Task<ApiResponse<TData>> ReadEnvelopeAsync<TData>(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<ApiResponse<TData>>(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("The response has no body.");

    /// <summary>
    /// Reads the data of a successful <see cref="ApiResponse{TData}"/> envelope.
    /// </summary>
    public static async Task<TData?> ReadDataAsync<TData>(this HttpResponseMessage response)
    {
        var envelope = await response.ReadEnvelopeAsync<TData>();
        Assert.True(envelope.IsSuccess);
        return envelope.Data;
    }

    /// <summary>
    /// Sends a GET request and reads the data of its successful <see cref="ApiResponse{TData}"/> envelope.
    /// </summary>
    public static async Task<TData?> GetDataAsync<TData>(this HttpClient client, string requestUri, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.ReadDataAsync<TData>();
    }
}
