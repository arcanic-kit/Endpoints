using Arcanic.Endpoints;
using Arcanic.FluentValidation;
using Arcanic.Mediator.Request.Abstractions;
using Arcanic.Result;
using CleanArchitecture.Application.UseCases.Products.Search;

namespace CleanArchitecture.WebApi.Endpoints.V1.Products.Search;

/// <summary>Read from the query string: <c>GET /v1/products?name=key&amp;take=10</c>.</summary>
public sealed record SearchProductsRequest(string? Name, int? Skip, int? Take);

public sealed record SearchProductsResponse(Guid Id, string Name, decimal Price);

public sealed class SearchProductsRequestValidator : AbstractValidator<SearchProductsRequest>
{
    public SearchProductsRequestValidator()
    {
        RuleFor(static request => request.Skip).GreaterThanOrEqualTo(0);
        RuleFor(static request => request.Take).InclusiveBetween(1, 100);
    }
}

public sealed class SearchProductsEndpoint(IMediator mediator) : IEndpoint<SearchProductsRequest, Result<IReadOnlyList<SearchProductsResponse>>>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get().InGroup<ProductsGroup>().Name("SearchProducts").Summary("Search products");

    public async Task<Result<IReadOnlyList<SearchProductsResponse>>> HandleAsync(SearchProductsRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new SearchProductsQuery(request.Name, request.Skip ?? 0, request.Take ?? 20), cancellationToken);

        return result.Map(static products => (IReadOnlyList<SearchProductsResponse>)products
            .Select(static product => new SearchProductsResponse(product.Id, product.Name, product.Price))
            .ToArray());
    }
}
