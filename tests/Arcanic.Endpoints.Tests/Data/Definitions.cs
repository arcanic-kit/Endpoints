using Microsoft.AspNetCore.Builder;

namespace Arcanic.Endpoints.Tests.Data.Definitions;

public sealed record SearchRequest(string Term, int Page);

public sealed record SearchResponse(string Term, int Page);

/// <summary>A POST that reads its request from the query string: <c>BindFrom</c> overrides the inferred body.</summary>
public sealed class SearchEndpoint : IEndpoint<SearchRequest, SearchResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Post("search").BindFrom(RequestSource.Parameters);

    public Task<SearchResponse> HandleAsync(SearchRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new SearchResponse(request.Term, request.Page));
}

public sealed record RenameRequest(string Name);

/// <summary>A PATCH: like a POST, its plain record request is read from the body.</summary>
public sealed class RenameEndpoint : IEndpoint<RenameRequest, string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Patch("rename");

    public Task<string> HandleAsync(RenameRequest request, CancellationToken cancellationToken) => Task.FromResult(request.Name);
}

/// <summary>Requires two policies, declared by two calls.</summary>
public sealed class SecuredEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get("secured").RequireAuthorization("reader").RequireAuthorization("writer");

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("secured");
}

/// <summary>Requires an authenticated user, with the default policy.</summary>
public sealed class AuthenticatedEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("authenticated").RequireAuthorization();

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("authenticated");
}

/// <summary>Metadata a group adds through its <c>Configure</c> callback.</summary>
public sealed class GroupMarker;

public sealed class PublicGroup : IEndpointGroup
{
    public static void Configure(IEndpointGroupDefinition group) =>
        group.Prefix("public").AllowAnonymous().Configure(static builder => builder.WithMetadata(new GroupMarker()));
}

public sealed class PublicStatusEndpoint : IEndpoint<string>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("status").InGroup<PublicGroup>();

    public Task<string> HandleAsync(CancellationToken cancellationToken) => Task.FromResult("up");
}
