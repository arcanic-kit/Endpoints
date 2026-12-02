using Arcanic.Result;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Result.Tests.Data;

public sealed record ProductRequest(int Id);

public sealed record ProductResponse(int Id, string Name);

/// <summary>
/// Fails according to the id: 0 not found, -1 two validation errors, -2 conflict, -3 failure. Succeeds otherwise.
/// </summary>
public sealed class GetProductEndpoint : IEndpoint<ProductRequest, Result<ProductResponse>>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("products/{id:int}");

    public Task<Result<ProductResponse>> HandleAsync(ProductRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(Find(request.Id));

    public static Result<ProductResponse> Find(int id) => id switch
    {
        0 => Error.NotFound("Product.NotFound", "Product 0 was not found."),
        -1 => Arcanic.Result.Result.Failure<ProductResponse>(
        [
            Error.Validation("Product.Id", "The id must be positive."),
            Error.Validation("Product.Range", "The id is out of range."),
        ]),
        -2 => Error.Conflict("Product.Conflict", "The product changed."),
        -3 => Error.Failure("Product.Failure", "Something went wrong."),
        _ => new ProductResponse(id, $"Product {id}"),
    };
}

/// <summary>Returns an untyped result: no content on success.</summary>
public sealed class DeleteProductEndpoint : IEndpoint<ProductRequest, Arcanic.Result.Result>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Delete("products/{id:int}");

    public Task<Arcanic.Result.Result> HandleAsync(ProductRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(request.Id == 0
            ? Arcanic.Result.Result.Failure(Error.NotFound("Product.NotFound", "Product 0 was not found."))
            : Arcanic.Result.Result.Success());
}

/// <summary>Returns an IResult, and converts its Result by hand.</summary>
public sealed class GetProductNameEndpoint(IEndpointContext context) : IEndpoint<ProductRequest, IResult>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("products/{id:int}/name");

    public Task<IResult> HandleAsync(ProductRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(GetProductEndpoint.Find(request.Id).ToHttpResult(context.HttpContext, static product => product.Name));
}
