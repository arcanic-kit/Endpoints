using CleanArchitecture.Domain.Products;

namespace CleanArchitecture.Application.Abstractions;

public interface IProductRepository
{
    Task<Product?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Product>> SearchAsync(string? name, int skip, int take, CancellationToken cancellationToken);

    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken);

    Task AddAsync(Product product, CancellationToken cancellationToken);

    Task RemoveAsync(Product product, CancellationToken cancellationToken);
}
