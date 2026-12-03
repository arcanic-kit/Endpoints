using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Arcanic.Endpoints.Conventions;
using Arcanic.Endpoints.Internal;
using Arcanic.Endpoints.Responses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arcanic.Endpoints;

/// <summary>
/// Endpoint and extension registration methods of <see cref="IArcanicEndpointsBuilder"/>.
/// Each endpoint is registered as its own class, with the configured lifetime. Registering the same endpoint twice has no effect.
/// </summary>
public static class ArcanicEndpointsBuilderExtensions
{
    // What registration reads from an endpoint class: its interfaces (the request and response types) and its
    // constructor (dependency injection creates it).
    private const DynamicallyAccessedMemberTypes EndpointMembers =
        DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicConstructors;

    /// <summary>
    /// Registers every endpoint class of an assembly.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <param name="assembly">The assembly to scan.</param>
    /// <param name="filter">Selects the endpoint classes to register, or <see langword="null"/> to register them all.</param>
    /// <returns>The builder.</returns>
    [RequiresUnreferencedCode(TrimmingMessages.Scanning)]
    public static IArcanicEndpointsBuilder AddEndpoints(this IArcanicEndpointsBuilder builder, Assembly assembly, Func<Type, bool>? filter = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(assembly);

        foreach (var endpointType in EndpointAssemblyScanner.Scan(assembly, builder.Configuration.IncludeInternalTypes))
        {
            if (filter is null || filter(endpointType))
            {
                Register(builder, endpointType);
            }
        }

        return builder;
    }

    /// <summary>
    /// Registers every endpoint class of several assemblies.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <param name="assemblies">The assemblies to scan.</param>
    /// <param name="filter">Selects the endpoint classes to register, or <see langword="null"/> to register them all.</param>
    /// <returns>The builder.</returns>
    [RequiresUnreferencedCode(TrimmingMessages.Scanning)]
    public static IArcanicEndpointsBuilder AddEndpoints(this IArcanicEndpointsBuilder builder, IEnumerable<Assembly> assemblies, Func<Type, bool>? filter = null)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var assembly in assemblies)
        {
            builder.AddEndpoints(assembly, filter);
        }

        return builder;
    }

    /// <summary>
    /// Registers every endpoint class of the assembly that contains a type.
    /// </summary>
    /// <typeparam name="TMarker">A type of the assembly to scan, for example <c>Program</c>.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <param name="filter">Selects the endpoint classes to register, or <see langword="null"/> to register them all.</param>
    /// <returns>The builder.</returns>
    [RequiresUnreferencedCode(TrimmingMessages.Scanning)]
    public static IArcanicEndpointsBuilder AddEndpointsFromAssemblyContaining<TMarker>(this IArcanicEndpointsBuilder builder, Func<Type, bool>? filter = null) =>
        builder.AddEndpoints(typeof(TMarker).Assembly, filter);

    /// <summary>
    /// Registers one endpoint.
    /// </summary>
    /// <typeparam name="TEndpoint">The endpoint class.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <returns>The builder.</returns>
    public static IArcanicEndpointsBuilder AddEndpoint<[DynamicallyAccessedMembers(EndpointMembers)] TEndpoint>(this IArcanicEndpointsBuilder builder)
        where TEndpoint : class, IEndpoint
    {
        ArgumentNullException.ThrowIfNull(builder);

        Register(builder, typeof(TEndpoint));
        return builder;
    }

    /// <summary>
    /// Replaces the response factory, to change the format of every response the library writes.
    /// </summary>
    /// <typeparam name="TFactory">The response factory, registered as a singleton. Derive from
    /// <see cref="DefaultEndpointResponseFactory"/> to change only part of the <see cref="ApiResponse{TData}"/> envelope, or
    /// use <see cref="ProblemDetailsEndpointResponseFactory"/> for problem details without an envelope.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <returns>The builder.</returns>
    public static IArcanicEndpointsBuilder UseResponseFactory<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TFactory>(this IArcanicEndpointsBuilder builder)
        where TFactory : class, IEndpointResponseFactory
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.Replace(ServiceDescriptor.Singleton<IEndpointResponseFactory, TFactory>());
        return builder;
    }

    /// <summary>
    /// Adds a response converter, which turns the responses of a family of types into HTTP results.
    /// </summary>
    /// <typeparam name="TConverter">The converter, registered as a singleton.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <returns>The builder.</returns>
    public static IArcanicEndpointsBuilder AddResponseConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TConverter>(this IArcanicEndpointsBuilder builder)
        where TConverter : class, IEndpointResponseConverter
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IEndpointResponseConverter, TConverter>());
        return builder;
    }

    /// <summary>
    /// Adds a convention, which changes every endpoint when it is mapped.
    /// </summary>
    /// <typeparam name="TConvention">The convention, registered as a singleton.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <returns>The builder.</returns>
    public static IArcanicEndpointsBuilder AddConvention<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TConvention>(this IArcanicEndpointsBuilder builder)
        where TConvention : class, IEndpointConvention
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IEndpointConvention, TConvention>());
        return builder;
    }

    private static void Register(IArcanicEndpointsBuilder builder, [DynamicallyAccessedMembers(EndpointMembers)] Type endpointType)
    {
        // Fail at registration rather than at mapping when the class doesn't declare a request and a response.
        EndpointShape.Of(endpointType);

        if (EndpointCatalog.GetOrAdd(builder.Services).Add(endpointType))
        {
            builder.Services.TryAdd(ServiceDescriptor.Describe(endpointType, endpointType, builder.Configuration.EndpointLifetime));
        }
    }
}
