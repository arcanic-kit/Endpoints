using CleanArchitecture.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace CleanArchitecture.Infrastructure;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services.AddSingleton<IProductRepository, InMemoryProductRepository>();
}
