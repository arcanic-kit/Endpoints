using Arcanic.Mediator.Command.Abstractions;
using Arcanic.Mediator.Command.Abstractions.Handler;
using Arcanic.Result;
using CleanArchitecture.Application.Abstractions;
using CleanArchitecture.Domain.Products;

namespace CleanArchitecture.Application.UseCases.Products.Create;

public sealed record CreateProductCommand(string Name, decimal Price) : ICommand<Result<Guid>>;

public sealed class CreateProductCommandHandler(IProductRepository products) : ICommandHandler<CreateProductCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(CreateProductCommand command, CancellationToken cancellationToken = default)
    {
        if (await products.NameExistsAsync(command.Name, null, cancellationToken))
        {
            return ProductErrors.DuplicateName(command.Name);
        }

        var product = Product.Create(command.Name, command.Price);

        if (product.IsFailure)
        {
            return product.Error;
        }

        await products.AddAsync(product.Value, cancellationToken);
        return product.Value.Id;
    }
}
