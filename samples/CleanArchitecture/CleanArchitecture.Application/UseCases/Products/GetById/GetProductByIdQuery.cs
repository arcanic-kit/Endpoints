using Arcanic.Mediator.Query.Abstractions;
using Arcanic.Mediator.Query.Abstractions.Handler;
using Arcanic.Result;
using CleanArchitecture.Application.Abstractions;
using CleanArchitecture.Domain.Products;

namespace CleanArchitecture.Application.UseCases.Products.GetById;

public sealed record GetProductByIdQuery(Guid Id) : IQuery<Result<ProductDto>>;

public sealed class GetProductByIdQueryHandler(IProductRepository products) : IQueryHandler<GetProductByIdQuery, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> HandleAsync(GetProductByIdQuery query, CancellationToken cancellationToken = default)
    {
        var product = await products.GetAsync(query.Id, cancellationToken);

        return product is null ? ProductErrors.NotFound(query.Id) : ProductDto.From(product);
    }
}
