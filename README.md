<p align="center">
  <img src="https://raw.githubusercontent.com/arcanic-kit/Endpoints/main/assets/images/logo.png" alt="Arcanic Endpoints logo" width="140" />
</p>

<h1 align="center">Arcanic Endpoints</h1>

<p align="center">
  ✨ The Request, Endpoint, Response (REPR) pattern for ASP.NET Core Minimal APIs —<br />
  one class per endpoint, with groups, binding, validation and <code>Result</code> support built in.
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/Arcanic.Endpoints"><img src="https://img.shields.io/nuget/v/Arcanic.Endpoints?style=for-the-badge&logo=nuget&logoColor=white&label=NuGet&color=8258E0" alt="NuGet version" /></a>
  <a href="https://www.nuget.org/packages/Arcanic.Endpoints"><img src="https://img.shields.io/nuget/dt/Arcanic.Endpoints?style=for-the-badge&logo=nuget&logoColor=white&label=Downloads&color=9B45D6" alt="NuGet downloads" /></a>
  <a href="https://github.com/arcanic-kit/Endpoints/actions/workflows/build-and-test.yml"><img src="https://img.shields.io/github/actions/workflow/status/arcanic-kit/Endpoints/build-and-test.yml?style=for-the-badge&logo=githubactions&logoColor=white&label=Build" alt="Build" /></a>
  <a href="https://dotnet.microsoft.com"><img src="https://img.shields.io/badge/.NET-10%20%7C%2011-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10 | 11" /></a>
  <a href="https://github.com/arcanic-kit/Endpoints/blob/main/LICENSE"><img src="https://img.shields.io/github/license/arcanic-kit/Endpoints?style=for-the-badge&color=B026B5" alt="MIT license" /></a>
</p>

## 🌟 Features

- 🧱 **One class per endpoint**: a request, an endpoint, a response. Dependencies come through the constructor
- 🗂️ **Endpoint groups**: route prefix, OpenAPI tags, authorization and filters, declared once and nested
- 🔌 **Request binding without attributes on the endpoint**: the JSON body, the route and query string, or a form, inferred from the HTTP method and the request type
- 📜 **OpenAPI from the types**: success responses, problems and validation errors are documented for you
- 🧯 **One response envelope by default**: every success and failure is an `ApiResponse<TData>`, or the format you choose (problem details, or your own): one factory decides how every response is written
- ✅ **[Arcanic.Result](https://github.com/arcanic-kit/Result)**: return `Result<T>`, and failures become failure responses with the right status code
- 🛡️ **[Arcanic.FluentValidation](https://github.com/arcanic-kit/FluentValidation)**: requests that have a validator are validated before the endpoint runs
- 🔭 **OpenTelemetry**: a span and a duration metric for every endpoint call, with one call
- 🚦 **Rate limiting**: request and write limits per caller, keyed on the signed-in user, with a `429` in your response format
- ❤️ **Health endpoints**: `/health` and `/alive` for your hosting platform's probes, answered before host filtering and authentication
- 🪶 **Light**: built on Minimal APIs, with no dependency beyond the ASP.NET Core shared framework

## 📦 Installation

```bash
dotnet add package Arcanic.Endpoints
dotnet add package Arcanic.Endpoints.Result             # endpoints that return Result / Result<T>
dotnet add package Arcanic.Endpoints.FluentValidation   # automatic request validation
dotnet add package Arcanic.Endpoints.OpenTelemetry      # tracing and metrics
dotnet add package Arcanic.Endpoints.Security           # rate limiting per caller
dotnet add package Arcanic.Endpoints.Health             # /health and /alive endpoints
```

> 🎯 Targets **.NET 10** and **.NET 11**. The core package depends only on the ASP.NET Core shared framework.
>
> ⚠️ Not compatible with trimming or Native AOT yet: endpoints are mapped through reflection. Apps that publish trimmed or with AOT get a build warning on `MapArcanicEndpoints`.
>
> 🔢 The major version follows .NET: **11.x** supports .NET 10 and 11.

## 🚀 Quick start

### 1️⃣ Write an endpoint

An endpoint implements `IEndpoint<TRequest, TResponse>`. Its static `Configure` method declares the route; `HandleAsync` handles a request.

```csharp
using Arcanic.Endpoints;

public sealed record CreateProductRequest(string Name, decimal Price);

public sealed record CreateProductResponse(Guid Id);

public sealed class CreateProductEndpoint(IProductStore store) : IEndpoint<CreateProductRequest, CreateProductResponse>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Post("products").Summary("Create a product");

    public async Task<CreateProductResponse> HandleAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var id = await store.AddAsync(request.Name, request.Price, cancellationToken);
        return new CreateProductResponse(id);
    }
}
```

### 2️⃣ Register and map the endpoints

```csharp
builder.Services
    .AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>();

var app = builder.Build();

app.MapArcanicEndpoints();
```

`POST /products` now reads the body, calls the endpoint and returns `200 OK` with the response.

### 3️⃣ Test it like any class

```csharp
var endpoint = new CreateProductEndpoint(store);

var response = await endpoint.HandleAsync(new CreateProductRequest("Keyboard", 49.90m), CancellationToken.None);
```

## 🗂️ Groups

A group gives its endpoints a route prefix, OpenAPI tags, authorization and filters. Groups nest with `IEndpointGroup<TParent>`.

```csharp
public sealed class ApiV1Group : IEndpointGroup
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("v1").RequireAuthorization();
}

public sealed class ProductsGroup : IEndpointGroup<ApiV1Group>
{
    public static void Configure(IEndpointGroupDefinition group) => group.Prefix("products").Tags("Products");
}

public sealed class GetProductEndpoint(IProductStore store) : IEndpoint<GetProductRequest, ProductResponse>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get("{id:guid}").InGroup<ProductsGroup>();   // GET /v1/products/{id}

    // ...
}
```

`group.Configure(builder => ...)` gives access to the `RouteGroupBuilder` for anything else, such as filters, rate limiting or output caching.

## 🔌 Binding

The request is read from the place that fits the endpoint. Choose another one with `endpoint.BindFrom(RequestSource.…)`.

| Request | Read from | Like |
|---------|-----------|------|
| `GET`, `DELETE`, `HEAD`, `OPTIONS` | route values and query string | `[AsParameters]` |
| A member marked `[FromRoute]`, `[FromQuery]`, `[FromBody]`, `[FromHeader]`… | where each attribute says | `[AsParameters]` |
| A member of type `IFormFile` or `IFormFileCollection` | the form | `[FromForm]` |
| Anything else | the JSON body | `[FromBody]` |

A route value and a body in one request:

```csharp
public sealed record UpdateProductBody(string Name, decimal Price);

public sealed record UpdateProductRequest([FromRoute] Guid Id, [FromBody] UpdateProductBody Body);

// endpoint.Put("{id:guid}")  →  PUT /v1/products/{id} with { "name": "...", "price": 10 }
```

An endpoint without a request implements `IEndpoint<TResponse>`. To read the current user or the `HttpContext`, inject `IEndpointContext`:

```csharp
public sealed class GetMyProfileEndpoint(IEndpointContext context, IProfileStore profiles) : IEndpoint<ProfileResponse>
{
    public static void Configure(IEndpointDefinition endpoint) => endpoint.Get("me");

    public Task<ProfileResponse> HandleAsync(CancellationToken cancellationToken) =>
        profiles.GetAsync(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken);
}
```

## 📤 Responses and errors

What an endpoint returns decides what the client gets:

| `TResponse` | HTTP response |
|-------------|---------------|
| Any value | `200 OK` with the value in an envelope |
| `Result<T>` (with `Arcanic.Endpoints.Result`) | `200 OK` with the value in an envelope, or a failure |
| `Result` (with `Arcanic.Endpoints.Result`) | `200 OK` with an envelope without data, or a failure |
| `IResult`, `Results<Ok<T>, NotFound>`… | written as is; typed results document themselves in OpenAPI |

Every response the library writes is an `ApiResponse<TData>` (`Arcanic.Endpoints.Responses`), so a client reads successes and failures the same way. A success always has a body, even without data:

```json
{
  "isSuccess": true,
  "message": "Request processed successfully.",
  "data": { "id": "6f1c…", "name": "Webcam" },
  "errors": null,
  "timestamp": "2026-12-03T14:30:00Z"
}
```

A failure has its status code, its title as the message (for a failed `Result`, the error type) and the message of each error:

```json
{
  "isSuccess": false,
  "message": "NotFound",
  "data": null,
  "errors": [ "Product 7 was not found." ],
  "timestamp": "2026-12-03T14:30:00Z"
}
```

The timestamp comes from the `TimeProvider` registered in the application, or the system clock. The OpenAPI document describes every response as its `ApiResponse<TData>`.

### Your own response format

`IEndpointResponseFactory` writes every success and failure, and describes them for OpenAPI. Derive from `DefaultEndpointResponseFactory` to change part of the envelope, for example the success message:

```csharp
public sealed class DoneResponseFactory : DefaultEndpointResponseFactory
{
    protected override string SuccessMessage => "Done.";
}

builder.Services.AddArcanicEndpoints().UseResponseFactory<DoneResponseFactory>();
```

For [RFC 9457 problem details](https://www.rfc-editor.org/rfc/rfc9457) without an envelope (the value as is, `204 No Content` for a `Result` without data), use `ProblemDetailsEndpointResponseFactory`. Call `builder.Services.AddProblemDetails()` too, to have problems go through `IProblemDetailsService` (trace id, customizations):

```csharp
builder.Services.AddArcanicEndpoints().UseResponseFactory<ProblemDetailsEndpointResponseFactory>();
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "NotFound",
  "status": 404,
  "detail": "Product 7 was not found.",
  "code": "Product.NotFound",
  "errors": [ { "code": "Product.NotFound", "message": "Product 7 was not found." } ]
}
```

Implement `IEndpointResponseFactory` yourself for any other format: `Ok`, `NoContent` and `Problem` write the responses, and the `Describe…` methods document them.

## ✅ Result

```csharp
builder.Services.AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>()
    .AddResultMapping();
```

```csharp
public sealed class GetProductEndpoint(IMediator mediator) : IEndpoint<GetProductRequest, Result<ProductResponse>>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Get("{id:guid}").InGroup<ProductsGroup>().ProducesProblem(StatusCodes.Status404NotFound);

    public async Task<Result<ProductResponse>> HandleAsync(GetProductRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new GetProductQuery(request.Id), cancellationToken);
        return result.Map(product => new ProductResponse(product.Id, product.Name));
    }
}
```

A failed result uses the status code of its first error's type:

| `ErrorType` | Status |
|-------------|--------|
| `Validation` | 400 |
| `Unauthorized` | 401 |
| `Forbidden` | 403 |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Failure` and anything else | 500 |

Change it with `AddResultMapping(options => options.StatusCodes[ErrorType.Conflict] = 422)` and `options.FallbackStatusCode`.

An endpoint that returns an `IResult`, for example a file, can still convert a result in the registered format with `result.ToHttpResult(context.HttpContext)`.

## 🛡️ Validation

```csharp
builder.Services.AddArcanicFluentValidation().AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>()
    .AddValidation();
```

Every endpoint whose request type has an `IValidator<TRequest>` validates it before running. An invalid request gets a `400` failure, and the endpoint isn't called:

```json
{
  "isSuccess": false,
  "message": "Validation failed.",
  "data": null,
  "errors": [ "'Name' must not be empty." ],
  "timestamp": "2026-12-03T14:30:00Z"
}
```

With `ProblemDetailsEndpointResponseFactory`, it's a validation problem whose `errors` group the messages by property.

Change the status, title or detail with `AddValidation(options => ...)`.

## 🔭 OpenTelemetry

Trace every endpoint call, and measure how long it takes:

```csharp
builder.Services.AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>()
    .AddValidation()
    .AddTelemetry(); // 🔭 that's all the endpoints need
```

`AddTelemetry()` plugs the endpoints into your app's OpenTelemetry setup. Your app still chooses where telemetry goes, as it already does for ASP.NET Core:

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddAspNetCoreInstrumentation())
    .WithMetrics(metrics => metrics.AddAspNetCoreInstrumentation())
    .UseOtlpExporter(); // Aspire dashboard, Jaeger, Grafana, ...
```

A request then reads as one trace. With [Arcanic.Mediator](https://github.com/arcanic-kit/Mediator)'s own `AddTelemetry()`, its spans nest under the endpoint:

```
POST v1/products
├─ Validate CreateProductRequest
└─ Handle CreateProductEndpoint
   └─ Send CreateProductCommand
      └─ Handle CreateProductCommandHandler
```

| Span | Attributes |
|------|------------|
| `Handle {Endpoint}`: creating the endpoint, `HandleAsync` and converting its response | `arcanic.endpoints.endpoint.type` |
| `Validate {Request}` (with `Arcanic.Endpoints.FluentValidation`) | `arcanic.endpoints.request.type`, `arcanic.endpoints.validator.type`, `arcanic.endpoints.validation.valid`, `arcanic.endpoints.validation.error_count` |

The validation span ends before the endpoint runs, so the two are siblings, and an invalid request has no `Handle` span. An invalid request isn't an error: the validation span tells it with `arcanic.endpoints.validation.valid`, and ASP.NET Core's request span with its `400`. When something throws, the span gets an `Error` status, an `error.type` attribute and the exception (type, message and stack trace) as a span event. If the client aborts the request, the resulting cancellation isn't counted as an error, on the span or in the metric.

📊 The metric `arcanic.endpoints.handle.duration` (histogram, seconds) records every endpoint call, with `arcanic.endpoints.endpoint.type` and, on failure, `error.type`. It leaves out binding, filters and writing the response, which ASP.NET Core's `http.server.request.duration` includes.

> 💡 `AddTelemetry(o => o.EnableMetrics = false)` keeps tracing only (or `EnableTracing = false` for metrics only). Not using `Arcanic.Endpoints.OpenTelemetry`? Subscribe directly with `AddSource("Arcanic.Endpoints")` and `AddMeter("Arcanic.Endpoints")`.
>
> 🔒 Exception messages often contain user input. `AddTelemetry(o => o.RecordExceptionMessages = false)` keeps them out of your telemetry backend; failed spans still get the status, `error.type`, and the types and stack traces of the exception and its inner exceptions.
>
> ⚡ With no listener attached, an endpoint call creates no span and allocates nothing extra.

## 🚦 Rate limiting

Limit how many requests each caller can make, with ASP.NET Core's rate limiter (`Arcanic.Endpoints.Security`):

```csharp
using Arcanic.Endpoints.Security.RateLimiting;

builder.Services.AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>()
    .AddRateLimiting(); // 300 requests and 60 writes per minute and per caller

app.UseAuthentication();
app.UseRateLimiter(); // after authentication, so requests are grouped by user
app.UseAuthorization();
app.MapArcanicEndpoints();
```

Every request counts towards `RequestLimit`, and a write (`POST`, `PUT`, `PATCH`, `DELETE`) also towards `WriteLimit`, both per `Window`. A caller is the signed-in user (the `NameIdentifier` or `sub` claim), or the IP address for anonymous requests, so a spoofed `X-Forwarded-For` can't get a user around the limits. A request over a limit gets a `429` with a `Retry-After` header, written by the response factory:

```json
{
  "isSuccess": false,
  "message": "Too many requests. Please try again later.",
  "data": null,
  "errors": [],
  "timestamp": "2026-12-03T14:30:00Z"
}
```

```csharp
.AddRateLimiting(options =>
{
    options.RequestLimit = 100;
    options.WriteLimit = null;                              // no separate write limit
    options.Window = TimeSpan.FromSeconds(30);
    options.PartitionKey = context => context.Request.Headers["X-Api-Key"].ToString();
    options.RejectionMessage = "Slow down.";
})
```

An endpoint opts out with `.Configure(builder => builder.DisableRateLimiting())`. `AddRateLimiting` sets the rate limiter's global limiter and rejection response; named policies you add with `AddRateLimiter` still work for the endpoints that use them.

## ❤️ Health endpoints

Answer your hosting platform's readiness and liveness probes (`Arcanic.Endpoints.Health`):

```csharp
using Arcanic.Endpoints.Health;

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddNpgSql(connectionString); // any check

builder.Services.AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>()
    .AddHealthEndpoints();
```

| Path | Runs | Answers |
|------|------|---------|
| `GET /health` | every check | `Healthy` (`200`) or `Unhealthy` (`503`) |
| `GET /alive` | only the checks tagged `live`, so a database outage never gets the app restarted | `Healthy` (`200`) or `Unhealthy` (`503`) |

There's nothing to add to the pipeline: the health endpoints answer before it. A probe usually comes with an internal IP address as its host, over plain HTTP and without a token, so host filtering (`AllowedHosts`), HTTPS redirection or an authorization fallback policy would otherwise refuse it. They're not rate limited, not in the OpenAPI document, and never show a check's detail. Change the paths and the tag with `AddHealthEndpoints(options => ...)` (`HealthPath`, `AlivePath`, `null` for no liveness endpoint, `LiveTag`).

## ⚙️ Endpoint options

| In `Configure` | Does |
|----------------|------|
| `Get`, `Post`, `Put`, `Patch`, `Delete`, `Methods` | Route pattern and HTTP methods |
| `InGroup<TGroup>()` | Group (prefix, tags, authorization, filters) |
| `BindFrom(RequestSource)` | Where the request is read from |
| `Name`, `Summary`, `Description`, `Tags` | Endpoint name and OpenAPI information |
| `ProducesProblem(404, 409)` | Documents problem responses |
| `AllowAnonymous()`, `RequireAuthorization("policy")` | Authorization |
| `MapWhen(services => ...)` | Maps the endpoint only when a condition holds at startup |
| `Configure(builder => ...)` | Anything else on the `RouteHandlerBuilder`: filters, rate limiting, `DisableAntiforgery`, `WithMetadata`… |

Registration options:

```csharp
builder.Services.AddArcanicEndpoints(options =>
{
    options.EndpointLifetime = ServiceLifetime.Scoped;   // default
    options.IncludeInternalTypes = false;                // default: only public endpoint classes are scanned
});
```

`AddEndpoint<TEndpoint>()` registers a single endpoint, `AddConvention<T>()` adds an `IEndpointConvention` that runs on every endpoint, and `AddResponseConverter<T>()` teaches the library a new response type.

## 🧪 Testing

Endpoints are plain classes: create one with its dependencies and call `HandleAsync`. With `Arcanic.Endpoints.Result`, the test reads the `Result` directly, with no `IResult` to unwrap. For endpoints that use `IEndpointContext`:

```csharp
var context = new EndpointContext(new DefaultHttpContext { User = user });
var endpoint = new GetMyProfileEndpoint(context, profiles);
```

## 🔁 Migrating from hand-written endpoints

If your API already has one class per endpoint, with a `MapEndpoint(IEndpointRouteBuilder app)` method and a static handler, it maps one to one:

| Hand-written | Arcanic.Endpoints |
|--------------|-------------------|
| `class X : IEndpoint` with `MapEndpoint(app)` | `class X : IEndpoint<TRequest, TResponse>` with `static Configure(endpoint)` |
| `app.MapPost("v1/products", HandleAsync)` | `endpoint.Post().InGroup<ProductsGroup>()` |
| `.WithTags("Products")` on every endpoint | `group.Tags("Products")` once |
| Services as handler parameters | Constructor parameters |
| `ClaimsPrincipal user` parameter | `IEndpointContext.User` |
| `.WithRequestValidation<TRequest>()` | Nothing: `AddValidation()` finds the validator |
| `if (result.IsFailure) return TypedResults.Json(..., statusCode: ...)` | `return result;` |
| `TypedResults.Ok(ApiResponse<T>.SuccessResponse(...))` | Nothing: the default factory writes `ApiResponse<T>` |
| Your own `ApiResponse<T>` class | `Arcanic.Endpoints.Responses.ApiResponse<TData>`, or your own `IEndpointResponseFactory` if its JSON differs |
| `.Produces<ApiResponse<T>>()` | Nothing: the factory describes the response |
| Reflection-based `AddEndpoints` / `MapEndpoints` | `AddArcanicEndpoints().AddEndpointsFromAssemblyContaining<Program>()` / `MapArcanicEndpoints()` |

Before:

```csharp
public class CreateProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("v1/products", HandleAsync)
            .WithRequestValidation<CreateProductRequest>()
            .WithTags("Products")
            .WithSummary("Create a product")
            .Produces<ApiResponse<CreateProductResponse>>();

    public static async Task<IResult> HandleAsync(
        CreateProductRequest req, IMediator mediator, CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new CreateProductCommand(req.Name, req.Price), cancellationToken);

        if (result.IsFailure)
        {
            return TypedResults.Json(
                ApiResponse<CreateProductResponse>.FailureResponse(result.Error.Type.ToString(), [result.Error.Description]),
                statusCode: result.Error.Type.ToStatusCode());
        }

        return TypedResults.Ok(ApiResponse<CreateProductResponse>.SuccessResponse(new CreateProductResponse(result.Value.Id)));
    }
}
```

After (the default `ApiResponse<TData>` writes the same JSON: `isSuccess`, `message`, `data`, `errors`, `timestamp`, with the error type as a failure's message):

```csharp
public sealed class CreateProductEndpoint(IMediator mediator) : IEndpoint<CreateProductRequest, Result<CreateProductResponse>>
{
    public static void Configure(IEndpointDefinition endpoint) =>
        endpoint.Post().InGroup<ProductsGroup>().Summary("Create a product");

    public async Task<Result<CreateProductResponse>> HandleAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new CreateProductCommand(request.Name, request.Price), cancellationToken);
        return result.Map(created => new CreateProductResponse(created.Id));
    }
}
```

Endpoints can move one at a time: hand-written endpoints and `MapArcanicEndpoints()` work side by side.

## 🧩 Packages

| Package | What it's for |
|---------|---------------|
| `Arcanic.Endpoints` | 🧱 Endpoint registration, groups, binding, mapping and the default response format |
| `Arcanic.Endpoints.Abstractions` | 🪶 `IEndpoint`, `IEndpointGroup`, `IEndpointContext`, `IEndpointResponseFactory`… Reference it from projects that only declare endpoints or extend the library |
| `Arcanic.Endpoints.Result` | ✅ `Result` and `Result<T>` responses |
| `Arcanic.Endpoints.FluentValidation` | 🛡️ Automatic request validation |
| `Arcanic.Endpoints.OpenTelemetry` | 🔭 Tracing and metrics: `AddTelemetry()` |
| `Arcanic.Endpoints.Security` | 🚦 Rate limiting per caller: `AddRateLimiting()` |
| `Arcanic.Endpoints.Health` | ❤️ `/health` and `/alive` ahead of the pipeline: `AddHealthEndpoints()` |

## 📂 Sample

[samples/CleanArchitecture](https://github.com/arcanic-kit/Endpoints/tree/main/samples/CleanArchitecture) is a Web API with Domain, Application (Arcanic.Mediator, Arcanic.Result), Infrastructure and WebApi layers. Each endpoint is a folder with its request, validator, endpoint and response:

```bash
dotnet run --project samples/CleanArchitecture/CleanArchitecture.WebApi
```

Then open http://localhost:5180/scalar/v1 to browse and call the API.

🔭 To see the traces and metrics, start it through [Aspire](https://aspire.dev) instead. The app host launches the API and opens the Aspire dashboard:

```bash
dotnet run --project samples/CleanArchitecture/CleanArchitecture.AppHost
```

## 💬 Support

- 🐛 [Report an issue](https://github.com/arcanic-kit/Endpoints/issues)
- 📝 [Release notes](https://github.com/arcanic-kit/Endpoints/releases)

## 📄 License

MIT — see [LICENSE](https://github.com/arcanic-kit/Endpoints/blob/main/LICENSE).
