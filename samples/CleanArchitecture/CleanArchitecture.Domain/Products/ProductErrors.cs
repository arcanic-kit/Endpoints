using Arcanic.Result;

namespace CleanArchitecture.Domain.Products;

public static class ProductErrors
{
    public static readonly Error InvalidPrice = Error.Validation("Product.InvalidPrice", "The price must be greater than zero.");

    public static Error NotFound(Guid id) => Error.NotFound("Product.NotFound", $"Product {id} was not found.");

    public static Error DuplicateName(string name) => Error.Conflict("Product.DuplicateName", $"A product named '{name}' already exists.");
}
