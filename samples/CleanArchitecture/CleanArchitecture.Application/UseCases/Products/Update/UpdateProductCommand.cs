using Arcanic.Mediator.Command.Abstractions;
using Arcanic.Mediator.Command.Abstractions.Handler;
using Arcanic.Result;
using CleanArchitecture.Application.Abstractions;
using CleanArchitecture.Domain.Products;

namespace CleanArchitecture.Application.UseCases.Products.Update;

public sealed record UpdateProductCommand(Guid Id, string Name, decimal Price) : ICommand<Result>;

public sealed class UpdateProductCommandHandler(IProductRepository products) : ICommandHandler<UpdateProductCommand, Result>
{
    public async Task<Result> HandleAsync(UpdateProductCommand command, CancellationToken cancellationToken = default)
    {
        var product = await products.GetAsync(command.Id, cancellationToken);

        if (product is null)
        {
            return ProductErrors.NotFound(command.Id);
        }

        if (await products.NameExistsAsync(command.Name, command.Id, cancellationToken))
        {
            return ProductErrors.DuplicateName(command.Name);
        }

        return product.Update(command.Name, command.Price);
    }
}
