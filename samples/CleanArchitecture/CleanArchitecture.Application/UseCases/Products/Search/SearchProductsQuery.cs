using Arcanic.Mediator.Query.Abstractions;
using Arcanic.Mediator.Query.Abstractions.Handler;
using Arcanic.Result;
using CleanArchitecture.Application.Abstractions;

namespace CleanArchitecture.Application.UseCases.Products.Search;

public sealed record SearchProductsQuery(string? Name, int Skip, int Take) : IQuery<Result<IReadOnlyList<ProductDto>>>;

public sealed class SearchProductsQueryHandler(IProductRepository products) : IQueryHandler<SearchProductsQuery, Result<IReadOnlyList<ProductDto>>>
{
    public async Task<Result<IReadOnlyList<ProductDto>>> HandleAsync(SearchProductsQuery query, CancellationToken cancellationToken = default)
    {
        var found = await products.SearchAsync(query.Name, query.Skip, query.Take, cancellationToken);

        return Result.Success<IReadOnlyList<ProductDto>>(found.Select(ProductDto.From).ToArray());
    }
}
