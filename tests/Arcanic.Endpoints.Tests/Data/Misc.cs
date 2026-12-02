using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;

namespace Arcanic.Endpoints.Tests.Data;

public sealed record UploadRequest(IFormFile File);

public sealed record UploadResponse(string FileName, long Length);

/// <summary>A form upload: the request has an IFormFile, so it is read from the form.</summary>
public sealed class UploadEndpoint : IEndpoint<UploadRequest, UploadResponse>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Post("files").Configure(static builder => builder.DisableAntiforgery());

    public Task<UploadResponse> HandleAsync(UploadRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new UploadResponse(request.File.FileName, request.File.Length));
}

public sealed record CurrentUserResponse(string Name);

/// <summary>No request; reads the user through IEndpointContext.</summary>
public sealed class CurrentUserEndpoint(IEndpointContext context) : IEndpoint<CurrentUserResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("me");

    public Task<CurrentUserResponse> HandleAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new CurrentUserResponse(context.User.Identity?.Name ?? "anonymous"));
}

public sealed record NoteRequest(int Id);

public sealed record NoteResponse(int Id, string Text);

/// <summary>A typed union result: written as is, and documents its own responses.</summary>
public sealed class GetNoteEndpoint : IEndpoint<NoteRequest, Results<Ok<NoteResponse>, NotFound>>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("notes/{id:int}");

    public Task<Results<Ok<NoteResponse>, NotFound>> HandleAsync(NoteRequest request, CancellationToken cancellationToken) =>
        Task.FromResult<Results<Ok<NoteResponse>, NotFound>>(request.Id == 0
            ? TypedResults.NotFound()
            : TypedResults.Ok(new NoteResponse(request.Id, "hello")));
}

/// <summary>Every piece of metadata the definition offers.</summary>
public sealed class DocumentedEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get("documented")
            .InGroup<AdminGroup>()
            .Name("Documented")
            .Summary("A summary")
            .Description("A description")
            .Tags("Extra")
            .AllowAnonymous()
            .ProducesProblem(404, 409);

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("documented");
}

public sealed class OptionalFeature;

/// <summary>Mapped only when <see cref="OptionalFeature"/> is registered.</summary>
public sealed class OptionalEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get("optional").MapWhen(static services => services.GetService<OptionalFeature>() is not null);

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("optional");
}
