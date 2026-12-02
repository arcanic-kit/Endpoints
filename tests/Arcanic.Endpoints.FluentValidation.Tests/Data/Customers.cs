using Arcanic.FluentValidation;

namespace Arcanic.Endpoints.FluentValidation.Tests.Data;

/// <summary>Counts endpoint calls, to check that an invalid request never reaches its endpoint.</summary>
public sealed class CallCounter
{
    public int Calls { get; set; }
}

public sealed record CreateCustomerRequest(string Name, int Age);

public sealed record CustomerResponse(string Name, int Age);

public sealed class CreateCustomerRequestValidator : AbstractValidator<CreateCustomerRequest>
{
    public CreateCustomerRequestValidator()
    {
        RuleFor(static request => request.Name).NotEmpty();
        RuleFor(static request => request.Age).GreaterThan(0);
    }
}

public sealed class CreateCustomerEndpoint(CallCounter counter) : IEndpoint<CreateCustomerRequest, CustomerResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Post("customers");

    public Task<CustomerResponse> HandleAsync(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        counter.Calls++;
        return Task.FromResult(new CustomerResponse(request.Name, request.Age));
    }
}

public sealed record SearchCustomersRequest(string? Name, int Take);

public sealed class SearchCustomersRequestValidator : AbstractValidator<SearchCustomersRequest>
{
    public SearchCustomersRequestValidator() => RuleFor(static request => request.Take).InclusiveBetween(1, 100);
}

/// <summary>A query-string request, validated the same way.</summary>
public sealed class SearchCustomersEndpoint : IEndpoint<SearchCustomersRequest, IReadOnlyList<CustomerResponse>>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("customers");

    public Task<IReadOnlyList<CustomerResponse>> HandleAsync(SearchCustomersRequest request, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CustomerResponse>>([new CustomerResponse(request.Name ?? "any", 30)]);
}

public sealed record PingRequest(string Message);

/// <summary>No validator is registered for its request.</summary>
public sealed class PingEndpoint : IEndpoint<PingRequest, string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Post("ping");

    public Task<string> HandleAsync(PingRequest request, CancellationToken cancellationToken) => Task.FromResult(request.Message);
}
