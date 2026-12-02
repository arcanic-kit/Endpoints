using Microsoft.AspNetCore.Mvc;

namespace Arcanic.Endpoints.Tests.Data;

public sealed record OrderResponse(Guid Id, string Product, int Quantity);

public sealed record CreateOrderRequest(string Product, int Quantity);

public sealed class CreateOrderEndpoint : IEndpoint<CreateOrderRequest, OrderResponse>
{
    public static readonly Guid CreatedId = Guid.Parse("8f1c2c4e-0b5a-4f43-9a0e-3d2b1c0d9e11");

    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Post().InGroup<OrdersGroup>().Name("CreateOrder").Summary("Create an order").Description("Creates an order.");

    public Task<OrderResponse> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new OrderResponse(CreatedId, request.Product, request.Quantity));
}

/// <summary>A GET request: the id comes from the route, the product from the query string.</summary>
public sealed record GetOrderRequest(Guid Id, string? Product);

public sealed class GetOrderEndpoint : IEndpoint<GetOrderRequest, OrderResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("{id:guid}").InGroup<OrdersGroup>();

    public Task<OrderResponse> HandleAsync(GetOrderRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new OrderResponse(request.Id, request.Product ?? "unknown", 1));
}

public sealed record UpdateOrderBody(string Product, int Quantity);

/// <summary>A route value and a body in one request.</summary>
public sealed record UpdateOrderRequest([FromRoute] Guid Id, [FromBody] UpdateOrderBody Body);

public sealed class UpdateOrderEndpoint : IEndpoint<UpdateOrderRequest, OrderResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Put("{id:guid}").InGroup<OrdersGroup>();

    public Task<OrderResponse> HandleAsync(UpdateOrderRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new OrderResponse(request.Id, request.Body.Product, request.Body.Quantity));
}
