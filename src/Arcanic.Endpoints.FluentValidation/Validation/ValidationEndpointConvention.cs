using System.Diagnostics.CodeAnalysis;
using Arcanic.Endpoints.Conventions;
using Arcanic.Endpoints.Responses;
using Arcanic.FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Arcanic.Endpoints.Validation;

/// <summary>
/// Adds a <see cref="ValidationEndpointFilter{TRequest}"/>, and the validation problem response, to every endpoint whose
/// request type has a registered validator.
/// </summary>
internal sealed class ValidationEndpointConvention(
    IServiceProviderIsService serviceChecker,
    IEndpointResponseFactory factory,
    IOptions<ArcanicEndpointsValidationOptions> options) : IEndpointConvention
{
    // Conventions run only from MapArcanicEndpoints, which already requires dynamic code and unreferenced code.
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Runs only from MapArcanicEndpoints, annotated with RequiresDynamicCode.")]
    public void Apply(EndpointDescriptor endpoint, RouteHandlerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentNullException.ThrowIfNull(builder);

        if (endpoint.RequestType is null
            || !serviceChecker.IsService(typeof(IValidator<>).MakeGenericType(endpoint.RequestType)))
        {
            return;
        }

        var filterType = typeof(ValidationEndpointFilter<>).MakeGenericType(endpoint.RequestType);
        var filter = (IEndpointFilter)Activator.CreateInstance(filterType, factory, options.Value)!;

        builder.AddEndpointFilter(filter);

        var problem = factory.DescribeValidationProblem();
        builder.Produces(options.Value.StatusCode, problem.Type, problem.ContentType);
    }
}
