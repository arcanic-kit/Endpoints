using System.Diagnostics;
using Arcanic.Endpoints.Diagnostics;
using Arcanic.FluentValidation;
using Arcanic.FluentValidation.Results;

namespace Arcanic.Endpoints.Validation;

/// <summary>
/// Runs a request validation inside a <c>Validate {Request}</c> span of the Arcanic Endpoints activity source.
/// </summary>
internal static class ValidationTelemetry
{
    internal const string RequestTypeTag = "arcanic.endpoints.request.type";
    internal const string ValidatorTypeTag = "arcanic.endpoints.validator.type";
    internal const string ValidTag = "arcanic.endpoints.validation.valid";
    internal const string ErrorCountTag = "arcanic.endpoints.validation.error_count";

    /// <summary>
    /// Validates <paramref name="request"/> inside its own span, which ends before the endpoint runs: the validation
    /// and the endpoint's <c>Handle</c> span are siblings. An invalid request isn't an error of the span: it is tagged
    /// with <c>arcanic.endpoints.validation.valid</c> and <c>arcanic.endpoints.validation.error_count</c>. Nor is a
    /// validation the client cancels by aborting the request.
    /// </summary>
    public static async Task<ValidationResult> ValidateAsync<TRequest>(IValidator<TRequest> validator, TRequest request, CancellationToken cancellationToken)
    {
        using var activity = EndpointTelemetry.ActivitySource.StartActivity(RequestTypeInfo<TRequest>.ValidateSpanName, ActivityKind.Internal);

        if (activity is { IsAllDataRequested: true })
        {
            activity.SetTag(RequestTypeTag, RequestTypeInfo<TRequest>.FullName);
            activity.SetTag(ValidatorTypeTag, TypeNames.GetFullName(validator.GetType()));
        }

        try
        {
            var result = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);

            if (activity is { IsAllDataRequested: true })
            {
                activity.SetTag(ValidTag, result.IsValid);
                activity.SetTag(ErrorCountTag, result.Errors.Count);
            }

            return result;
        }
        catch (Exception exception) when (!EndpointTelemetry.IsRequestAborted(exception, cancellationToken))
        {
            EndpointTelemetry.RecordException(activity, exception);
            throw;
        }
    }

    /// <summary>
    /// Telemetry strings for a request type, computed once per type.
    /// </summary>
    private static class RequestTypeInfo<TRequest>
    {
        public static readonly string FullName = TypeNames.GetFullName(typeof(TRequest));

        public static readonly string ValidateSpanName = "Validate " + TypeNames.GetDisplayName(typeof(TRequest));
    }
}
