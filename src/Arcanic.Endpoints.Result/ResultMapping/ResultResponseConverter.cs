using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Arcanic.Endpoints.Responses;
using Arcanic.Result;
using Microsoft.AspNetCore.Http;

namespace Arcanic.Endpoints.ResultMapping;

/// <summary>
/// Converts the <see cref="Arcanic.Result.Result"/> and <see cref="Result{TValue}"/> responses of endpoints.
/// </summary>
internal sealed class ResultResponseConverter(IEndpointResponseFactory factory, ResultProblemMapper mapper) : IEndpointResponseConverter
{
    private static readonly MethodInfo CreateTypedMethod =
        typeof(ResultResponseConverter).GetMethod(nameof(CreateTyped), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public bool CanConvert(Type responseType)
    {
        ArgumentNullException.ThrowIfNull(responseType);

        return responseType == typeof(Arcanic.Result.Result) || GetValueType(responseType) is not null;
    }

    // Converters run only from MapArcanicEndpoints, which already requires dynamic code and unreferenced code.
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Runs only from MapArcanicEndpoints, annotated with RequiresDynamicCode.")]
    [UnconditionalSuppressMessage("Trimming", "IL2060", Justification = "Runs only from MapArcanicEndpoints, annotated with RequiresUnreferencedCode.")]
    public Func<TResponse, HttpContext, IResult> CreateConverter<TResponse>()
    {
        if (typeof(TResponse) == typeof(Arcanic.Result.Result))
        {
            Func<Arcanic.Result.Result, HttpContext, IResult> untyped = Convert;
            return (Func<TResponse, HttpContext, IResult>)(object)untyped;
        }

        var valueType = GetValueType(typeof(TResponse)) ?? throw new InvalidOperationException(
            $"'{typeof(TResponse)}' is not a Result. Check CanConvert before calling CreateConverter.");

        // TResponse is Result<TValue>, so the typed converter is a Func<TResponse, HttpContext, IResult>.
        return (Func<TResponse, HttpContext, IResult>)CreateTypedMethod
            .MakeGenericMethod(valueType)
            .Invoke(this, BindingFlags.DoNotWrapExceptions, null, [], null)!;
    }

    public IEnumerable<EndpointResponseDescription> Describe(Type responseType)
    {
        ArgumentNullException.ThrowIfNull(responseType);

        var valueType = GetValueType(responseType);

        return [valueType is null ? factory.DescribeNoContent() : factory.DescribeOk(valueType)];
    }

    private Func<Result<TValue>, HttpContext, IResult> CreateTyped<TValue>() =>
        (result, httpContext) =>
        {
            ArgumentNullException.ThrowIfNull(result);

            return result.IsSuccess
                ? factory.Ok(result.Value, httpContext)
                : factory.Problem(mapper.ToProblem(result), httpContext);
        };

    private IResult Convert(Arcanic.Result.Result result, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.IsSuccess
            ? factory.NoContent(httpContext)
            : factory.Problem(mapper.ToProblem(result), httpContext);
    }

    private static Type? GetValueType(Type responseType) =>
        responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>)
            ? responseType.GetGenericArguments()[0]
            : null;
}
