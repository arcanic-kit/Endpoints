using Arcanic.Endpoints;
using Arcanic.FluentValidation;
using CleanArchitecture.Application;
using CleanArchitecture.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Problem responses go through IProblemDetailsService, which adds the trace id to every problem.
builder.Services.AddProblemDetails();

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

// Validators are stateless, so they can be singletons.
builder.Services
    .AddArcanicFluentValidation(options => options.ValidatorLifetime = ServiceLifetime.Singleton)
    .AddValidatorsFromAssemblyContaining<Program>();

// One class per endpoint, found by scanning; Result responses and request validation come from the add-ons.
builder.Services
    .AddArcanicEndpoints()
    .AddEndpointsFromAssemblyContaining<Program>()
    .AddResultMapping()
    .AddValidation();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapArcanicEndpoints();

app.Run();
