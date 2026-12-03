using Arcanic.Endpoints.Diagnostics;
using Arcanic.Endpoints.Responses;
using Arcanic.FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Validation;

/// <summary>
/// Validates an endpoint's request before the endpoint runs, and answers with a validation problem when it is invalid.
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
internal sealed class ValidationEndpointFilter<TRequest>(IEndpointResponseFactory factory, ArcanicEndpointsValidationOptions options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var request = FindRequest(context);

        if (request is null)
        {
            return await next(context).ConfigureAwait(false);
        }

        var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
        var result = EndpointTelemetry.IsTracingEnabled
            ? await ValidationTelemetry.ValidateAsync(validator, request, context.HttpContext.RequestAborted).ConfigureAwait(false)
            : await validator.ValidateAsync(request, context.HttpContext.RequestAborted).ConfigureAwait(false);

        if (result.IsValid)
        {
            return await next(context).ConfigureAwait(false);
        }

        var problem = new EndpointProblem(options.StatusCode, options.Title)
        {
            Detail = options.Detail,
            Errors = result.Errors
                .Select(static failure => new EndpointProblemError(failure.ErrorCode ?? string.Empty, failure.ErrorMessage, failure.PropertyName))
                .ToArray(),
        };

        return factory.Problem(problem, context.HttpContext);
    }

    private static TRequest? FindRequest(EndpointFilterInvocationContext context)
    {
        foreach (var argument in context.Arguments)
        {
            if (argument is TRequest request)
            {
                return request;
            }
        }

        return default;
    }
}
