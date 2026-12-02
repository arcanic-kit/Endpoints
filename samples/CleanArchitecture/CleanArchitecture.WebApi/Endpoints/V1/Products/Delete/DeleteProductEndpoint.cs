using Arcanic.Endpoints;
using Arcanic.Mediator.Request.Abstractions;
using Arcanic.Result;
using CleanArchitecture.Application.UseCases.Products.Delete;

namespace CleanArchitecture.WebApi.Endpoints.V1.Products.Delete;

public sealed record DeleteProductRequest(Guid Id);

public sealed class DeleteProductEndpoint(IMediator mediator) : IEndpoint<DeleteProductRequest, Result>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Delete("{id:guid}")
            .InGroup<ProductsGroup>()
            .Name("DeleteProduct")
            .Summary("Delete a product")
            .ProducesProblem(StatusCodes.Status404NotFound);

    public Task<Result> HandleAsync(DeleteProductRequest request, CancellationToken cancellationToken) =>
        mediator.SendAsync(new DeleteProductCommand(request.Id), cancellationToken);
}
