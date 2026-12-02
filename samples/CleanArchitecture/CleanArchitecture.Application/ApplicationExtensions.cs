using System.Reflection;
using Arcanic.Mediator;
using Arcanic.Mediator.Abstractions.Configuration;
using Arcanic.Mediator.Command;
using Arcanic.Mediator.Query;
using Microsoft.Extensions.DependencyInjection;

namespace CleanArchitecture.Application;

public static class ApplicationExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddArcanicMediator(configuration =>
            {
                configuration.MediatorLifetime = InstanceLifetime.Scoped;
                configuration.HandlerLifetime = InstanceLifetime.Scoped;
            })
            .AddCommands(Assembly.GetExecutingAssembly())
            .AddQueries(Assembly.GetExecutingAssembly());

        return services;
    }
}
