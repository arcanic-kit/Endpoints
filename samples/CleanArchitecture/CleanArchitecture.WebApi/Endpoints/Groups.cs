using Arcanic.Endpoints;

namespace CleanArchitecture.WebApi.Endpoints;

/// <summary>Version 1 of the API: every endpoint under <c>/v1</c>.</summary>
public sealed class ApiV1Group : IEndpointGroup
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("v1");
}

/// <summary>The product endpoints: <c>/v1/products</c>, tagged for OpenAPI.</summary>
public sealed class ProductsGroup : IEndpointGroup<ApiV1Group>
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("products").Tags("Products");
}
