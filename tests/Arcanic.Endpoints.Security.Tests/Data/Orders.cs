namespace Arcanic.Endpoints.Security.Tests.Data;

public sealed record OrderResponse(Guid Id, string Product, int Quantity);

public sealed record CreateOrderRequest(string Product, int Quantity);

/// <summary>A write: counts towards the write limit as well as the request limit.</summary>
public sealed class CreateOrderEndpoint : IEndpoint<CreateOrderRequest, OrderResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Post("v1/orders");

    public Task<OrderResponse> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new OrderResponse(Guid.NewGuid(), request.Product, request.Quantity));
}

public sealed record GetOrderRequest(Guid Id);

/// <summary>A read: counts towards the request limit only.</summary>
public sealed class GetOrderEndpoint : IEndpoint<GetOrderRequest, OrderResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("v1/orders/{id:guid}");

    public Task<OrderResponse> HandleAsync(GetOrderRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new OrderResponse(request.Id, "book", 1));
}
