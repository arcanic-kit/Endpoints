using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Finds the endpoint classes of an assembly.
/// </summary>
[RequiresUnreferencedCode(TrimmingMessages.Scanning)]
internal static class EndpointAssemblyScanner
{
    public static IEnumerable<Type> Scan(Assembly assembly, bool includeInternalTypes)
    {
        foreach (var type in GetLoadableTypes(assembly))
        {
            if (type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false }
                && typeof(IEndpoint).IsAssignableFrom(type)
                && (includeInternalTypes || type.IsVisible))
            {
                yield return type;
            }
        }
    }

    private static Type[] GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>().ToArray();
        }
    }
}
