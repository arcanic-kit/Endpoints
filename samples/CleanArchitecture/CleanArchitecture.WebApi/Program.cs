using Arcanic.Endpoints;
using Arcanic.Endpoints.Health;
using Arcanic.Endpoints.Security.RateLimiting;
using Arcanic.FluentValidation;
using CleanArchitecture.Application;
using CleanArchitecture.Infrastructure;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

// Validators are stateless, so they can be singletons.
builder.Services
    .AddArcanicFluentValidation(options => options.ValidatorLifetime = ServiceLifetime.Singleton)
    .AddValidatorsFromAssemblyContaining<Program>();

// One class per endpoint, found by scanning; Result responses, request validation, telemetry, rate limiting (per caller,
// requests and writes) and the /health and /alive endpoints come from the add-ons.
builder.Services
    .AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>()
    .AddResultMapping()
    .AddValidation()
    .AddTelemetry()
    .AddRateLimiting()
    .AddHealthEndpoints();

// App-wide OpenTelemetry setup. The endpoints' and the mediator's spans and metrics join it through their AddTelemetry()
// calls. Exported over OTLP: run CleanArchitecture.AppHost and Aspire sets the OTEL_* environment variables (endpoint,
// service name), so everything shows up in the Aspire dashboard. Run on its own, the API sends to the OTLP default
// (localhost:4317), and the export fails quietly when nothing listens there.
builder.Services.AddOpenTelemetry()
    .WithTracing(static tracing => tracing.AddAspNetCoreInstrumentation())
    .WithMetrics(static metrics => metrics.AddAspNetCoreInstrumentation())
    .UseOtlpExporter();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseRateLimiter();
app.MapArcanicEndpoints();

app.Run();
