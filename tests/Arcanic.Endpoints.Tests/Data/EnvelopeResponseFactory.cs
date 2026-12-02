using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Tests.Data;

public sealed record Envelope<TData>(bool Success, TData Data);

/// <summary>Wraps every successful value in an envelope, like an API with its own response format.</summary>
public sealed class EnvelopeResponseFactory : DefaultEndpointResponseFactory
{
    public override IResult Ok<TValue>(TValue value, HttpContext httpContext) =>
        TypedResults.Ok(new Envelope<TValue>(true, value));

    public override EndpointResponseDescription DescribeOk(Type valueType) =>
        new(StatusCodes.Status200OK, typeof(Envelope<>).MakeGenericType(valueType), "application/json");
}
