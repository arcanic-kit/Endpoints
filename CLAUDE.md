# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Restore dependencies
dotnet restore Arcanic.Endpoints.slnx

# Build
dotnet build Arcanic.Endpoints.slnx --configuration Release --no-restore

# Tests use xunit.v3 on Microsoft Testing Platform (opted in via global.json), so
# dotnet test takes --solution/--project and MTP options, not VSTest ones (--filter, --collect).

# Run all tests (core package and the add-ons, end to end on an in-memory test server)
dotnet test --solution Arcanic.Endpoints.slnx --configuration Release --no-build

# Run tests with coverage (coverlet.MTP, Cobertura output)
dotnet test --solution Arcanic.Endpoints.slnx --configuration Release --no-build --results-directory ./coverage --coverlet --coverlet-output-format cobertura

# Merge that coverage into ./coverage/report and check the minimums CI enforces (line 90%, branch 80%)
dotnet tool restore
bash .github/scripts/coverage-report.sh ./coverage

# Start the sample from the Release build and check its endpoints over HTTP, as CI does
bash .github/scripts/smoke-test-sample.sh Release

# Run a single test class (xunit filters: --filter-class, --filter-method, --filter-trait)
dotnet test --project tests/Arcanic.Endpoints.Tests --filter-class "Arcanic.Endpoints.Tests.BindingTests"

# Pack NuGet packages (only src/ projects are packable)
dotnet pack Arcanic.Endpoints.slnx --configuration Release --no-build --output ./packages

# Run the sample (OpenAPI UI at http://localhost:5180/scalar/v1)
dotnet run --project samples/CleanArchitecture/CleanArchitecture.WebApi

# Run the sample through Aspire, with its traces and metrics in the Aspire dashboard
dotnet run --project samples/CleanArchitecture/CleanArchitecture.AppHost
```

## What this is

The REPR (Request, Endpoint, Response) pattern on top of ASP.NET Core Minimal APIs, packaged like the other Arcanic kit libraries. Each endpoint is a class: a static `Configure(IEndpointDefinition)` declares the route and metadata at startup, without creating the endpoint, and an instance `HandleAsync` handles each request, with dependencies from the constructor.

## Packages (`src/`)

- **`Arcanic.Endpoints.Abstractions`**: interfaces only (`IEndpoint`, `IEndpoint<TRequest, TResponse>`, `IEndpoint<TResponse>`, `IEndpointGroup`, `IEndpointGroup<TParent>`, the two definition interfaces, `RequestSource`, `IEndpointContext`, `IArcanicEndpointsBuilder`, `ArcanicEndpointsConfiguration`), plus `Responses/` (`IEndpointResponseFactory`, `IEndpointResponseConverter`, `EndpointProblem`, the `ApiResponse<TData>` envelope…) and `Conventions/` (`IEndpointConvention`, `EndpointDescriptor`). `RootNamespace` is `Arcanic.Endpoints`
- **`Arcanic.Endpoints`**: registration (`AddArcanicEndpoints`, `AddEndpoints…`, `UseResponseFactory`, `AddConvention`, `AddResponseConverter`), `MapArcanicEndpoints`, `EndpointContext`, the response factories in `Responses/` (`DefaultEndpointResponseFactory`, the default, writes every response as an `ApiResponse<TData>`, always `200` on success, a failure's title as its message and its errors' messages; `ProblemDetailsEndpointResponseFactory`, opt-in, writes values as is, `204` and RFC 9457 problem details), and the engine in `Internal/`
- **`Arcanic.Endpoints.Result`**: `AddResultMapping`, a response converter for `Result`/`Result<T>`, `ToHttpResult`. Depends on `Arcanic.Result`. Public types live in `Arcanic.Endpoints`, internals in `Arcanic.Endpoints.ResultMapping`: never a namespace ending in `.Result`, which would hide the `Result` type
- **`Arcanic.Endpoints.FluentValidation`**: `AddValidation`, a convention that adds a validation filter to endpoints whose request has a registered `IValidator<T>`. Depends on `Arcanic.FluentValidation`
- **`Arcanic.Endpoints.OpenTelemetry`**: `AddTelemetry`, which subscribes the library's `ActivitySource` and `Meter` to the app's OpenTelemetry providers and sets `RecordExceptionMessages`. Depends on `OpenTelemetry.Api.ProviderBuilderExtensions` only; the app picks the SDK setup and exporters
- **`Arcanic.Endpoints.Security`**: `AddRateLimiting`, a global limiter per caller (requests and writes) whose `429` is written by the response factory: `RateLimiting/RateLimiterSetup`, an `IConfigureOptions<RateLimiterOptions>`. ASP.NET Core's rate limiter, no other dependency. The app still calls `UseRateLimiter()`. Every rate limiting type, public ones included, lives in `RateLimiting/` and the `Arcanic.Endpoints.Security.RateLimiting` namespace, so apps add `using Arcanic.Endpoints.Security.RateLimiting;`
- **`Arcanic.Endpoints.Health`**: `AddHealthEndpoints`, `/health` and `/alive` answered by `HealthEndpointsStartupFilter`, inserted first in the services so it runs ahead of host filtering and the whole pipeline. ASP.NET Core's health checks, no other dependency. Unlike the other add-ons, every type, public ones included, is in the `Arcanic.Endpoints.Health` namespace, so apps add `using Arcanic.Endpoints.Health;`

All packages reference ASP.NET Core through `FrameworkReference Microsoft.AspNetCore.App` (in `src/Directory.Build.props`), so they have no other Microsoft package dependency.

## Telemetry (`src/Arcanic.Endpoints/Diagnostics/`)

- **`ArcanicEndpointsDiagnostics`** (public): the source, meter and metric names. **`EndpointTelemetry`** (internal, visible to the FluentValidation and OpenTelemetry add-ons): the static `ActivitySource`/`Meter` named `Arcanic.Endpoints`, the `arcanic.endpoints.handle.duration` histogram, exception recording
- `EndpointMapper.InvokeAsync` checks `EndpointTelemetry.IsEnabled` and only then goes through a separate `InvokeTracedAsync`, so the untraced path allocates no closure. The `Handle {Endpoint}` span covers resolving the endpoint, `HandleAsync` and the response conversion
- The validation filter wraps only `ValidateAsync` in a `Validate {Request}` span (`Validation/ValidationTelemetry`), so it ends before the endpoint runs and the two spans are siblings
- Not errors: an `OperationCanceledException` once `RequestAborted` has fired (`EndpointTelemetry.IsRequestAborted`). With `RecordExceptionMessages` off, the exception event's `exception.stacktrace` is `DescribeWithoutMessages`: `ToString()` with inner exceptions, minus every message
- Arcanic.Mediator has the same code in `MediatorTelemetry` and `TypeNames`: `RecordException`, `DescribeWithoutMessages`, the cancellation rule and the type names are copies, with no shared package. Fix both repositories together, so traces of both libraries read the same
- The add-ons that use these internals set `ExactProjectReferenceVersions` (`src/Directory.Build.targets`), so their packages depend on exactly the same `Arcanic.Endpoints` version. A new add-on that needs core internals sets it too
- Telemetry test classes carry `[Collection(TelemetryCollection.Name)]` (`tests/Shared`), a collection that runs on its own: the source is process-wide, so a listener would otherwise see, and switch on tracing for, tests running in parallel. They also call endpoints no other test uses (`Data/Traced.cs`). `TelemetryCollector` (`tests/Shared`) listens with `ActivityListener`/`MeterListener`; `tests/Arcanic.Endpoints.OpenTelemetry.Tests` runs `AddTelemetry()` against the real SDK

## Engine (`src/Arcanic.Endpoints/Internal/`)

- **`EndpointCatalog`**: the registered endpoint types, a single instance stored in the service collection
- **`EndpointMapper`**: for each endpoint, reads its shape (`EndpointShape`: request and response types from the implemented interface), runs its static `Configure` (`StaticConfiguration`, a generic method called through `MakeGenericMethod`), resolves its group (`EndpointGroupTree`, parents first, each group mapped once), picks the request source (`RequestSourceResolver`) and the response conversion (`ResponsePlan`), then maps one Minimal API handler. The handler is a lambda whose request parameter carries `[FromBody]`, `[AsParameters]` or `[FromForm]`, so the framework does the binding
- **Order of metadata**: definition (name, OpenAPI, auth) → response descriptions → `ProducesProblem` → conventions → the endpoint's `Configure(builder => ...)` callbacks
- `TRequest` is constrained to `notnull` in the handler: without it, the binder treats an unconstrained generic parameter as nullable and lets a missing body through as `null`
- Per request: the handler sets the scoped `EndpointContext`, resolves the endpoint from `RequestServices`, calls `HandleAsync` with `HttpContext.RequestAborted`, and converts the response

## Conventions

- File-scoped namespaces matching folders; generic files named like `IEndpoint[TRequest, TResponse].cs`
- `.editorconfig` holds the code style and the build enforces it: file-scoped namespaces, braces, explicit accessibility, `_camelCase` private fields, the default formatting (IDE0055) and no unused usings (IDE0005). `dotnet format` fixes most of it
- XML docs on every public member (`GenerateDocumentationFile` + `TreatWarningsAsErrors`)
- Trimming and Native AOT are not supported, but declared: `MapArcanicEndpoints` and the assembly-scanning `AddEndpoints…` carry `[RequiresUnreferencedCode]`/`[RequiresDynamicCode]`, the internal mapping classes (`EndpointMapper`, `ResponsePlan`…) carry them at class level, and the generic registration methods annotate what they need with `[DynamicallyAccessedMembers]`. The trim and AOT analyzers run on `src/` (`src/Directory.Build.props`), so new reflection must be annotated; code reached only from mapping, like conventions and response converters, uses `[UnconditionalSuppressMessage]` with that justification
- `ArgumentNullException.ThrowIfNull` for arguments; `ConfigureAwait(false)` on library awaits; exception messages name the fix
- Registration is idempotent (`TryAdd`, `TryAddEnumerable`, the catalog ignores duplicates)
- Tests: `Method_Condition_Expected` names with Arrange/Act/Assert comments, plain xUnit `Assert`, fixtures under `Data/`. HTTP behavior is tested end to end with `EndpointTestHost` (`tests/Shared`, linked into every test project), which runs a `WebApplication` on `TestServer`

## Breaking changes and versioning

The major version follows the .NET major version (11.x for .NET 10/11), not SemVer, so a minor release may contain breaking changes; list them in `.github/release-notes/v<version>.md` with migration guidance. `VersionPrefix` lives in `src/Directory.Build.props` (the release workflow takes the version from the tag). Package validation only checks that the API is the same across target frameworks: there is no baseline version and no CI check of the version settings.

## Build configuration

- **`Directory.Build.props`** (root): nullable, implicit usings, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `GenerateDocumentationFile` everywhere (IDE0005 needs it; tests and samples silence CS1591), `IsPackable=false` by default, `ContinuousIntegrationBuild` on GitHub Actions
- **`tests/Directory.Build.props`** imports `System.Net.Http.Json` globally: the SDK only does so from `net11.0` on, so a per-file using fails IDE0005 there and is required on `net10.0`
- **`src/Directory.Build.props`**: target frameworks `net10.0;net11.0`, the ASP.NET Core framework reference, `IsPackable=true`, NuGet metadata, version, package validation
- **`src/Directory.Build.targets`**: with `ExactProjectReferenceVersions=true`, a package depends on the exact version of its project references (`[11.0.0]`)
- **`tests/Directory.Build.props`**: target frameworks, `OutputType Exe` (xunit.v3), the test host, xunit and coverlet packages, and the shared helpers in `tests/Shared`
- **`samples/Directory.Build.props`**: `net11.0` only. Keep samples single-targeted: Aspire cannot start a multi-targeted project. The AppHost uses `Microsoft.NET.Sdk` with `Aspire.Hosting.AppHost` and `Aspire.Hosting.Dotnet`, and adds the API by path with `AddDotnetProject` (no `Projects.*` class)
- **`Directory.Packages.props`**: central package management. `Microsoft.AspNetCore.TestHost` tracks each target framework's release line
