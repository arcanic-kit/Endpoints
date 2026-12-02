using Arcanic.Endpoints;
using Arcanic.Mediator.Request.Abstractions;
using Arcanic.Result;
using CleanArchitecture.Application.UseCases.Products.Create;

namespace CleanArchitecture.WebApi.Endpoints.V1.Products.Create;

public sealed class CreateProductEndpoint(IMediator mediator) : IEndpoint<CreateProductRequest, Result<CreateProductResponse>>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Post()
            .InGroup<ProductsGroup>()
            .Name("CreateProduct")
            .Summary("Create a product")
            .Description("Creates a product. Product names are unique.")
            .ProducesProblem(StatusCodes.Status409Conflict);

    public async Task<Result<CreateProductResponse>> HandleAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new CreateProductCommand(request.Name, request.Price), cancellationToken);

        return result.Map(static id => new CreateProductResponse(id));
    }
}
