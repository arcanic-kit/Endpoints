using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// Infers where a request is read from when its endpoint doesn't choose. See <see cref="RequestSource"/>.
/// </summary>
[RequiresUnreferencedCode(TrimmingMessages.Mapping)]
internal static class RequestSourceResolver
{
    private static readonly HashSet<string> MethodsWithoutBody = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Get,
        HttpMethods.Delete,
        HttpMethods.Head,
        HttpMethods.Options,
    };

    public static RequestSource Resolve(Type requestType, IReadOnlyList<string> httpMethods)
    {
        if (httpMethods.All(MethodsWithoutBody.Contains) || HasBindingAttribute(requestType))
        {
            return RequestSource.Parameters;
        }

        return HasFormFile(requestType) ? RequestSource.Form : RequestSource.Body;
    }

    private static bool HasBindingAttribute(Type requestType)
    {
        // Positional record parameters carry their attributes on the constructor parameter, not on the property.
        var properties = requestType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Any(static property => property.GetCustomAttributes(inherit: true).Any(IsBindingAttribute));

        return properties || requestType
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .SelectMany(static constructor => constructor.GetParameters())
            .Any(static parameter => parameter.GetCustomAttributes(inherit: true).Any(IsBindingAttribute));
    }

    private static bool IsBindingAttribute(object attribute) =>
        attribute is IFromRouteMetadata
            or IFromQueryMetadata
            or IFromHeaderMetadata
            or IFromBodyMetadata
            or IFromFormMetadata
            or IFromServiceMetadata;

    private static bool HasFormFile(Type requestType) =>
        requestType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Any(static property => typeof(IFormFile).IsAssignableFrom(property.PropertyType)
                || typeof(IFormFileCollection).IsAssignableFrom(property.PropertyType));
}
