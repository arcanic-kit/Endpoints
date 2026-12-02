using Arcanic.Endpoints.Responses;
using Microsoft.Extensions.Options;

namespace Arcanic.Endpoints.ResultMapping;

/// <summary>
/// Turns a failed result into an <see cref="EndpointProblem"/>.
/// </summary>
/// <remarks>
/// The status code comes from the first error's type, the title is that type's name, the code is the first error's code,
/// and every error is listed with its code and description.
/// </remarks>
internal sealed class ResultProblemMapper(IOptions<ArcanicEndpointsResultOptions> options)
{
    private readonly ArcanicEndpointsResultOptions _options = options.Value;

    public EndpointProblem ToProblem(Arcanic.Result.Result result)
    {
        var first = result.Error;
        var errors = result.Errors;

        return new EndpointProblem(_options.GetStatusCode(first.Type), first.Type.ToString())
        {
            Detail = errors.Count == 1 ? first.Description : _options.MultipleErrorsDetail,
            Code = first.Code,
            Errors = errors.Select(static error => new EndpointProblemError(error.Code, error.Description)).ToArray(),
        };
    }
}
