using System.Collections.Concurrent;
using CleanArchitecture.Application.Abstractions;
using CleanArchitecture.Domain.Products;

namespace CleanArchitecture.Infrastructure;

/// <summary>
/// Keeps products in memory, seeded with a few examples. Stands in for a database.
/// </summary>
public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<Guid, Product> _products = new();

    public InMemoryProductRepository()
    {
        foreach (var (name, price) in new[] { ("Keyboard", 49.90m), ("Mouse", 19.90m), ("Monitor", 249m) })
        {
            var product = Product.Create(name, price).Value;
            _products[product.Id] = product;
        }
    }

    public Task<Product?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_products.GetValueOrDefault(id));

    public Task<IReadOnlyList<Product>> SearchAsync(string? name, int skip, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Product>>(_products.Values
            .Where(product => name is null || product.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
            .OrderBy(static product => product.Name, StringComparer.Ordinal)
            .Skip(skip)
            .Take(take)
            .ToArray());

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken) =>
        Task.FromResult(_products.Values.Any(product =>
            product.Id != exceptId && string.Equals(product.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        _products[product.Id] = product;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Product product, CancellationToken cancellationToken)
    {
        _products.TryRemove(product.Id, out _);
        return Task.CompletedTask;
    }
}
