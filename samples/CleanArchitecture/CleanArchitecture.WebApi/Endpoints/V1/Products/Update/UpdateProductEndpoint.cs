using Arcanic.Endpoints;
using Arcanic.FluentValidation;
using Arcanic.Mediator.Request.Abstractions;
using Arcanic.Result;
using CleanArchitecture.Application.UseCases.Products.Update;
using Microsoft.AspNetCore.Mvc;

namespace CleanArchitecture.WebApi.Endpoints.V1.Products.Update;

public sealed record UpdateProductBody(string Name, decimal Price);

/// <summary>A route value and a body in one request: <c>PUT /v1/products/{id}</c> with <c>{ "name": ..., "price": ... }</c>.</summary>
public sealed record UpdateProductRequest([FromRoute] Guid Id, [FromBody] UpdateProductBody Body);

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(static request => request.Body.Name).NotEmpty().MaximumLength(100);
        RuleFor(static request => request.Body.Price).GreaterThan(0);
    }
}

/// <summary>Returns no data: <c>200 OK</c> with an envelope without data on success.</summary>
public sealed class UpdateProductEndpoint(IMediator mediator) : IEndpoint<UpdateProductRequest, Result>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Put("{id:guid}")
            .InGroup<ProductsGroup>()
            .Name("UpdateProduct")
            .Summary("Update a product")
            .ProducesProblem(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);

    public Task<Result> HandleAsync(UpdateProductRequest request, CancellationToken cancellationToken) =>
        mediator.SendAsync(new UpdateProductCommand(request.Id, request.Body.Name, request.Body.Price), cancellationToken);
}
