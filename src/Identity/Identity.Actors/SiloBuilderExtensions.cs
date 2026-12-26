using Dilcore.Identity.Actors.Profiles;
using Dilcore.Identity.Actors.Storage;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Identity.Actors;

/// <summary>
/// Extension methods for configuring UserGrainStorage.
/// </summary>
public static class SiloBuilderExtensions
{
    /// <summary>
    /// Adds the UserGrainStorage provider to the silo.
    /// </summary>
    /// <param name="siloBuilder">The silo builder.</param>
    /// <returns>The silo builder.</returns>
    public static ISiloBuilder AddUserGrainStorage(this ISiloBuilder siloBuilder)
    {
        siloBuilder.ConfigureServices(RegisterUserGrainStorage);

        return siloBuilder;
    }

    private static void RegisterUserGrainStorage(IServiceCollection services)
    {
        services.AddAutoMapper(AddUserStateMaps);
        services.AddKeyedSingleton<IGrainStorage>("UserStore", CreateUserGrainStorage);
    }

    private static void AddUserStateMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(UserStateMappingProfile).Assembly);

    private static UserGrainStorage CreateUserGrainStorage(IServiceProvider serviceProvider, object? key) =>
        ActivatorUtilities.CreateInstance<UserGrainStorage>(serviceProvider);
}
