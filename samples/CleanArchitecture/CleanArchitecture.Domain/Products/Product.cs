using Arcanic.Result;

namespace CleanArchitecture.Domain.Products;

public sealed class Product
{
    private Product(Guid id, string name, decimal price)
    {
        Id = id;
        Name = name;
        Price = price;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public decimal Price { get; private set; }

    public static Result<Product> Create(string name, decimal price) =>
        price <= 0 ? ProductErrors.InvalidPrice : new Product(Guid.NewGuid(), name.Trim(), price);

    public Result Update(string name, decimal price)
    {
        if (price <= 0)
        {
            return ProductErrors.InvalidPrice;
        }

        Name = name.Trim();
        Price = price;
        return Result.Success();
    }
}
