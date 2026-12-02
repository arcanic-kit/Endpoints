using Arcanic.Endpoints;
using Arcanic.Mediator.Request.Abstractions;
using Arcanic.Result;
using CleanArchitecture.Application.UseCases.Products.GetById;

namespace CleanArchitecture.WebApi.Endpoints.V1.Products.GetById;

public sealed record GetProductByIdRequest(Guid Id);

public sealed record GetProductByIdResponse(Guid Id, string Name, decimal Price);

public sealed class GetProductByIdEndpoint(IMediator mediator) : IEndpoint<GetProductByIdRequest, Result<GetProductByIdResponse>>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get("{id:guid}")
            .InGroup<ProductsGroup>()
            .Name("GetProductById")
            .Summary("Get a product")
            .ProducesProblem(StatusCodes.Status404NotFound);

    public async Task<Result<GetProductByIdResponse>> HandleAsync(GetProductByIdRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new GetProductByIdQuery(request.Id), cancellationToken);

        return result.Map(static product => new GetProductByIdResponse(product.Id, product.Name, product.Price));
    }
}
