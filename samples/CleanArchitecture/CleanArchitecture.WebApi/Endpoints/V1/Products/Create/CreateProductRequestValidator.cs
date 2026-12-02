using Arcanic.FluentValidation;

namespace CleanArchitecture.WebApi.Endpoints.V1.Products.Create;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(static request => request.Name).NotEmpty().MaximumLength(100);
        RuleFor(static request => request.Price).GreaterThan(0);
    }
}
