using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.MediatR.Extensions;

public static class MediatRServiceCollectionExtensions
{
    public static IServiceCollection AddMediatRInfrastructure(this IServiceCollection services, Assembly assembly, Action<MediatRServiceConfiguration>? configuration = null)
    {
        services.AddMediatR(Configure);

        void Configure(MediatRServiceConfiguration cfg) => ConfigureMediatR(cfg, assembly, configuration);

        services.AddValidatorsFromAssembly(assembly);

        return services;
    }

    private static void ConfigureMediatR(
        MediatRServiceConfiguration cfg,
        Assembly assembly,
        Action<MediatRServiceConfiguration>? configuration)
    {
        cfg.RegisterServicesFromAssembly(assembly);
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TracingBehavior<,>));
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        configuration?.Invoke(cfg);
    }
}
