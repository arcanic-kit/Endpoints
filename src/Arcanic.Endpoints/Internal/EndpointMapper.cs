using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Arcanic.Endpoints.Conventions;
using Arcanic.Endpoints.Diagnostics;
using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Maps the registered endpoints to Minimal API route handlers.
/// </summary>
/// <remarks>
/// Each endpoint becomes one route handler whose parameters are the request (bound like a <c>[FromBody]</c>,
/// <c>[AsParameters]</c> or <c>[FromForm]</c> parameter) and the <see cref="HttpContext"/>. The handler resolves the
/// endpoint from the request's services, calls it, and converts its response with the endpoint's <see cref="ResponsePlan"/>.
/// </remarks>
[RequiresUnreferencedCode(TrimmingMessages.Mapping)]
[RequiresDynamicCode(TrimmingMessages.DynamicCode)]
internal static class EndpointMapper
{
    private static readonly MethodInfo MapWithRequestMethod =
        typeof(EndpointMapper).GetMethod(nameof(MapWithRequest), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo MapWithoutRequestMethod =
        typeof(EndpointMapper).GetMethod(nameof(MapWithoutRequest), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static void MapAll(IEndpointRouteBuilder routes)
    {
        var services = routes.ServiceProvider;

        var catalog = services.GetService<EndpointCatalog>() ?? throw new InvalidOperationException(
            "Arcanic Endpoints is not registered. Call services.AddArcanicEndpoints().AddEndpoints(typeof(Program).Assembly) before MapArcanicEndpoints.");

        var factory = services.GetRequiredService<IEndpointResponseFactory>();
        var converters = services.GetServices<IEndpointResponseConverter>().ToArray();
        var conventions = services.GetServices<IEndpointConvention>().ToArray();
        var groups = new EndpointGroupTree(routes);

        foreach (var endpointType in catalog.EndpointTypes)
        {
            Map(endpointType, services, groups, factory, converters, conventions);
        }
    }

    private static void Map(
        Type endpointType,
        IServiceProvider services,
        EndpointGroupTree groups,
        IEndpointResponseFactory factory,
        IEndpointResponseConverter[] converters,
        IEndpointConvention[] conventions)
    {
        var shape = EndpointShape.Of(endpointType);

        var definition = new EndpointDefinition(endpointType);
        StaticConfiguration.ConfigureEndpoint(endpointType, definition);
        definition.EnsureRouted();

        if (!definition.ShouldMap(services))
        {
            return;
        }

        var routes = groups.Resolve(definition.GroupType);
        var response = ResponsePlan.Create(shape.ResponseType, factory, converters);
        var pattern = definition.RoutePattern!;

        RequestSource? source = null;
        RouteHandlerBuilder builder;
        MethodInfo handleMethod;

        if (shape.RequestType is null)
        {
            handleMethod = typeof(IEndpoint<>).MakeGenericType(shape.ResponseType).GetMethod(nameof(IEndpoint<>.HandleAsync))!;
            builder = (RouteHandlerBuilder)MapWithoutRequestMethod
                .MakeGenericMethod(endpointType, shape.ResponseType)
                .Invoke(null, BindingFlags.DoNotWrapExceptions, null, [routes, pattern, definition.RouteMethods, response.Converter], null)!;
        }
        else
        {
            source = definition.Source ?? RequestSourceResolver.Resolve(shape.RequestType, definition.RouteMethods);
            handleMethod = typeof(IEndpoint<,>).MakeGenericType(shape.RequestType, shape.ResponseType).GetMethod(nameof(IEndpoint<,>.HandleAsync))!;
            builder = (RouteHandlerBuilder)MapWithRequestMethod
                .MakeGenericMethod(endpointType, shape.RequestType, shape.ResponseType)
                .Invoke(null, BindingFlags.DoNotWrapExceptions, null, [routes, pattern, definition.RouteMethods, source.Value, response.Converter], null)!;
        }

        definition.ApplyMetadata(builder);
        response.Describe(builder, handleMethod);

        foreach (var statusCode in definition.ProblemStatusCodes)
        {
            var problem = factory.DescribeProblem(statusCode);
            builder.Produces(problem.StatusCode, problem.Type, problem.ContentType);
        }

        var descriptor = new EndpointDescriptor(
            endpointType,
            shape.RequestType,
            shape.ResponseType,
            source,
            pattern,
            definition.RouteMethods,
            definition.GroupType);

        foreach (var convention in conventions)
        {
            convention.Apply(descriptor, builder);
        }

        definition.ApplyCustomizations(builder);
    }

    private static RouteHandlerBuilder MapWithRequest<TEndpoint, TRequest, TResponse>(
        IEndpointRouteBuilder routes,
        string pattern,
        string[] httpMethods,
        RequestSource source,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TRequest, TResponse>
        where TRequest : notnull
    {
        // The attribute on each lambda's request parameter tells the Minimal API binder where to read it from.
        // The notnull constraint makes the binder see the request as required: without it, an unconstrained TRequest
        // reads as nullable, so a missing body would reach the endpoint as null instead of being answered with 400.
        Delegate handler = source switch
        {
            RequestSource.Body => ([FromBody] TRequest request, HttpContext httpContext) =>
                InvokeAsync<TEndpoint, TRequest, TResponse>(request, httpContext, convert),
            RequestSource.Parameters => ([AsParameters] TRequest request, HttpContext httpContext) =>
                InvokeAsync<TEndpoint, TRequest, TResponse>(request, httpContext, convert),
            RequestSource.Form => ([FromForm] TRequest request, HttpContext httpContext) =>
                InvokeAsync<TEndpoint, TRequest, TResponse>(request, httpContext, convert),
            _ => throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown request source."),
        };

        return routes.MapMethods(pattern, httpMethods, handler);
    }

    private static RouteHandlerBuilder MapWithoutRequest<TEndpoint, TResponse>(
        IEndpointRouteBuilder routes,
        string pattern,
        string[] httpMethods,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TResponse>
    {
        var handler = (HttpContext httpContext) => InvokeAsync<TEndpoint, TResponse>(httpContext, convert);

        return routes.MapMethods(pattern, httpMethods, handler);
    }

    // Each call runs inside a span when telemetry is listened to. The traced path is a separate method: a lambda
    // capturing the parameters here would allocate its closure on every call, traced or not.
    private static Task<IResult> InvokeAsync<TEndpoint, TRequest, TResponse>(
        TRequest request,
        HttpContext httpContext,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TRequest, TResponse>
        where TRequest : notnull =>
        EndpointTelemetry.IsEnabled
            ? InvokeTracedAsync<TEndpoint, TRequest, TResponse>(request, httpContext, convert)
            : InvokeCoreAsync<TEndpoint, TRequest, TResponse>(request, httpContext, convert);

    private static Task<IResult> InvokeAsync<TEndpoint, TResponse>(
        HttpContext httpContext,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TResponse> =>
        EndpointTelemetry.IsEnabled
            ? InvokeTracedAsync<TEndpoint, TResponse>(httpContext, convert)
            : InvokeCoreAsync<TEndpoint, TResponse>(httpContext, convert);

    private static Task<IResult> InvokeTracedAsync<TEndpoint, TRequest, TResponse>(
        TRequest request,
        HttpContext httpContext,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TRequest, TResponse>
        where TRequest : notnull =>
        EndpointTelemetry.TraceHandleAsync<TEndpoint>(
            () => InvokeCoreAsync<TEndpoint, TRequest, TResponse>(request, httpContext, convert),
            httpContext.RequestAborted);

    private static Task<IResult> InvokeTracedAsync<TEndpoint, TResponse>(
        HttpContext httpContext,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TResponse> =>
        EndpointTelemetry.TraceHandleAsync<TEndpoint>(
            () => InvokeCoreAsync<TEndpoint, TResponse>(httpContext, convert),
            httpContext.RequestAborted);

    private static async Task<IResult> InvokeCoreAsync<TEndpoint, TRequest, TResponse>(
        TRequest request,
        HttpContext httpContext,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TRequest, TResponse>
        where TRequest : notnull
    {
        var endpoint = Resolve<TEndpoint>(httpContext);
        var response = await endpoint.HandleAsync(request, httpContext.RequestAborted).ConfigureAwait(false);

        return convert(response, httpContext);
    }

    private static async Task<IResult> InvokeCoreAsync<TEndpoint, TResponse>(
        HttpContext httpContext,
        Func<TResponse, HttpContext, IResult> convert)
        where TEndpoint : class, IEndpoint<TResponse>
    {
        var endpoint = Resolve<TEndpoint>(httpContext);
        var response = await endpoint.HandleAsync(httpContext.RequestAborted).ConfigureAwait(false);

        return convert(response, httpContext);
    }

    private static TEndpoint Resolve<TEndpoint>(HttpContext httpContext)
        where TEndpoint : class
    {
        var services = httpContext.RequestServices;

        // Set before the endpoint is created, so its constructor may already read the request.
        services.GetRequiredService<EndpointContext>().HttpContext = httpContext;

        return services.GetRequiredService<TEndpoint>();
    }
}
