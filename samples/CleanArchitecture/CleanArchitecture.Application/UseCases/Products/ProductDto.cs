using CleanArchitecture.Domain.Products;

namespace CleanArchitecture.Application.UseCases.Products;

public sealed record ProductDto(Guid Id, string Name, decimal Price)
{
    public static ProductDto From(Product product) => new(product.Id, product.Name, product.Price);
}
