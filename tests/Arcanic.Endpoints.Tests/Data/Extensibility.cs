using System.Globalization;
using Arcanic.Endpoints.Conventions;
using Arcanic.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.Tests.Data.Extensibility;

/// <summary>Records the descriptor a convention received, as endpoint metadata.</summary>
public sealed record ConventionMarker(EndpointDescriptor Descriptor);

public sealed class MarkerConvention : IEndpointConvention
{
    public void Apply(EndpointDescriptor endpoint, RouteHandlerBuilder builder) => builder.WithMetadata(new ConventionMarker(endpoint));
}

/// <summary>Sets the summary, to show when conventions run relative to the definition and the endpoint's callbacks.</summary>
public sealed class SummaryConvention : IEndpointConvention
{
    public const string Summary = "From the convention";

    public void Apply(EndpointDescriptor endpoint, RouteHandlerBuilder builder) => builder.WithSummary(Summary);
}

public sealed class SummarizedEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("summarized").Summary("From the definition");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("summarized");
}

public sealed class CustomizedEndpoint : IEndpoint<string>
{
    public const string Summary = "From the endpoint's callback";

    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get("customized").Summary("From the definition").Configure(static builder => builder.WithSummary(Summary));

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("customized");
}

public sealed record Money(decimal Amount, string Currency);

/// <summary>Writes <see cref="Money"/> as plain text, for example <c>12.50 EUR</c>.</summary>
public sealed class MoneyResponseConverter : IEndpointResponseConverter
{
    public bool CanConvert(Type responseType) => responseType == typeof(Money);

    public Func<TResponse, HttpContext, IResult> CreateConverter<TResponse>() =>
        static (response, _) =>
        {
            var money = (Money)(object)response!;
            return TypedResults.Text(string.Create(CultureInfo.InvariantCulture, $"{money.Amount:0.00} {money.Currency}"));
        };

    public IEnumerable<EndpointResponseDescription> Describe(Type responseType) =>
        [new EndpointResponseDescription(StatusCodes.Status200OK, typeof(string), "text/plain")];
}

public sealed class PriceEndpoint : IEndpoint<Money>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("price");

    public Task<Money> HandleAsync(CancellationToken cancellationToken) => Task.FromResult(new Money(12.5m, "EUR"));
}
