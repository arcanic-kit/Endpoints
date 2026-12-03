using System.Diagnostics.CodeAnalysis;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// The request and response types of an endpoint class, read from the endpoint interface it implements.
/// </summary>
internal sealed record EndpointShape(Type EndpointType, Type? RequestType, Type ResponseType)
{
    public static EndpointShape Of([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] Type endpointType)
    {
        var endpointInterfaces = endpointType
            .GetInterfaces()
            .Where(static type => type.IsGenericType
                && (type.GetGenericTypeDefinition() == typeof(IEndpoint<,>) || type.GetGenericTypeDefinition() == typeof(IEndpoint<>)))
            .ToArray();

        if (endpointInterfaces.Length == 0)
        {
            throw new InvalidOperationException(
                $"'{endpointType.FullName}' implements IEndpoint directly. Implement IEndpoint<TRequest, TResponse>, or IEndpoint<TResponse> for an endpoint without a request.");
        }

        if (endpointInterfaces.Length > 1)
        {
            throw new InvalidOperationException(
                $"'{endpointType.FullName}' implements several endpoint interfaces ({string.Join(", ", endpointInterfaces.Select(static type => type.Name))}). An endpoint class handles one request type and one response type: split it into one class per endpoint.");
        }

        var arguments = endpointInterfaces[0].GetGenericArguments();

        return arguments.Length == 2
            ? new EndpointShape(endpointType, arguments[0], arguments[1])
            : new EndpointShape(endpointType, null, arguments[0]);
    }
}
