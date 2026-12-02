using Arcanic.Mediator.Command.Abstractions;
using Arcanic.Mediator.Command.Abstractions.Handler;
using Arcanic.Result;
using CleanArchitecture.Application.Abstractions;
using CleanArchitecture.Domain.Products;

namespace CleanArchitecture.Application.UseCases.Products.Delete;

public sealed record DeleteProductCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteProductCommandHandler(IProductRepository products) : ICommandHandler<DeleteProductCommand, Result>
{
    public async Task<Result> HandleAsync(DeleteProductCommand command, CancellationToken cancellationToken = default)
    {
        var product = await products.GetAsync(command.Id, cancellationToken);

        if (product is null)
        {
            return ProductErrors.NotFound(command.Id);
        }

        await products.RemoveAsync(product, cancellationToken);
        return Result.Success();
    }
}
