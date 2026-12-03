using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Calls the static <c>Configure</c> method of an endpoint or a group known only by its <see cref="Type"/>.
/// </summary>
[RequiresUnreferencedCode(TrimmingMessages.Mapping)]
[RequiresDynamicCode(TrimmingMessages.DynamicCode)]
internal static class StaticConfiguration
{
    private static readonly MethodInfo ConfigureEndpointMethod =
        typeof(StaticConfiguration).GetMethod(nameof(ConfigureEndpointCore), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo ConfigureGroupMethod =
        typeof(StaticConfiguration).GetMethod(nameof(ConfigureGroupCore), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static void ConfigureEndpoint(Type endpointType, IEndpointDefinition definition) =>
        ConfigureEndpointMethod.MakeGenericMethod(endpointType).Invoke(null, BindingFlags.DoNotWrapExceptions, null, [definition], null);

    public static void ConfigureGroup(Type groupType, IEndpointGroupDefinition definition) =>
        ConfigureGroupMethod.MakeGenericMethod(groupType).Invoke(null, BindingFlags.DoNotWrapExceptions, null, [definition], null);

    private static void ConfigureEndpointCore<TEndpoint>(IEndpointDefinition definition)
        where TEndpoint : IEndpoint =>
        TEndpoint.Configure(definition);

    private static void ConfigureGroupCore<TGroup>(IEndpointGroupDefinition definition)
        where TGroup : IEndpointGroup =>
        TGroup.Configure(definition);
}
