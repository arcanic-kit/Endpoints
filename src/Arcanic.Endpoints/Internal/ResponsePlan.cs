using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace Arcanic.Endpoints.Internal;

/// <summary>
/// How an endpoint's response becomes an HTTP result, and how that result is described for OpenAPI.
/// </summary>
/// <param name="Converter">A <c>Func&lt;TResponse, HttpContext, IResult&gt;</c>.</param>
/// <param name="Descriptions">The responses to document.</param>
/// <param name="ResponseType">The endpoint's response type.</param>
[RequiresUnreferencedCode(TrimmingMessages.Mapping)]
[RequiresDynamicCode(TrimmingMessages.DynamicCode)]
internal sealed record ResponsePlan(Delegate Converter, IReadOnlyList<EndpointResponseDescription> Descriptions, Type ResponseType)
{
    private static readonly MethodInfo CreateMethod =
        typeof(ResponsePlan).GetMethod(nameof(CreateCore), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo PopulateMetadataMethod =
        typeof(ResponsePlan).GetMethod(nameof(PopulateMetadataCore), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>
    /// Picks the conversion of a response type: the first converter that accepts it, then <see cref="IResult"/> as is,
    /// then <see cref="IEndpointResponseFactory.Ok{TValue}"/>.
    /// </summary>
    public static ResponsePlan Create(Type responseType, IEndpointResponseFactory factory, IReadOnlyList<IEndpointResponseConverter> converters) =>
        (ResponsePlan)CreateMethod.MakeGenericMethod(responseType).Invoke(null, BindingFlags.DoNotWrapExceptions, null, [factory, converters], null)!;

    /// <summary>
    /// Adds the OpenAPI metadata of the response: the descriptions, and the metadata a typed result such as
    /// <c>Results&lt;Ok&lt;T&gt;, NotFound&gt;</c> declares about itself.
    /// </summary>
    public void Describe(RouteHandlerBuilder builder, MethodInfo handleMethod)
    {
        foreach (var description in Descriptions)
        {
            builder.Produces(description.StatusCode, description.Type, description.ContentType);
        }

        if (typeof(IEndpointMetadataProvider).IsAssignableFrom(ResponseType))
        {
            var populate = PopulateMetadataMethod.MakeGenericMethod(ResponseType);
            builder.Add(endpointBuilder =>
                populate.Invoke(null, BindingFlags.DoNotWrapExceptions, null, [handleMethod, endpointBuilder], null));
        }
    }

    private static ResponsePlan CreateCore<TResponse>(IEndpointResponseFactory factory, IReadOnlyList<IEndpointResponseConverter> converters)
    {
        var responseType = typeof(TResponse);

        foreach (var converter in converters)
        {
            if (converter.CanConvert(responseType))
            {
                return new ResponsePlan(converter.CreateConverter<TResponse>(), converter.Describe(responseType).ToArray(), responseType);
            }
        }

        if (typeof(IResult).IsAssignableFrom(responseType))
        {
            Func<TResponse, HttpContext, IResult> passThrough = static (response, _) =>
                response as IResult ?? throw new InvalidOperationException("The endpoint returned a null IResult.");

            return new ResponsePlan(passThrough, [], responseType);
        }

        Func<TResponse, HttpContext, IResult> ok = (response, httpContext) => factory.Ok(response, httpContext);
        return new ResponsePlan(ok, [factory.DescribeOk(responseType)], responseType);
    }

    private static void PopulateMetadataCore<TResult>(MethodInfo method, EndpointBuilder builder)
        where TResult : IEndpointMetadataProvider =>
        TResult.PopulateMetadata(method, builder);
}
