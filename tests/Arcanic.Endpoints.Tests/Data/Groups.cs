namespace Arcanic.Endpoints.Tests.Data;

public sealed class ApiGroup : IEndpointGroup
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("v1");
}

public sealed class OrdersGroup : IEndpointGroup<ApiGroup>
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("orders").Tags("Orders");
}

public sealed class AdminGroup : IEndpointGroup<ApiGroup>
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("admin").RequireAuthorization("admin");
}

public sealed class CycleAGroup : IEndpointGroup<CycleBGroup>
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("a");
}

public sealed class CycleBGroup : IEndpointGroup<CycleAGroup>
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("b");
}
