using Microsoft.Extensions.DependencyInjection;
using Orleans.Configuration;
using Orleans.Storage;
using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

public class FailingStoreConfigurator : ISiloConfigurator
{
    private const string InnerStore = "inner";
    private const string InnerRelationshipStore = "inner-relationships";

    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddMemoryGrainStorage(InnerStore);
        siloBuilder.AddMemoryGrainStorage(InnerRelationshipStore);
        siloBuilder.UseInMemoryReminderService();
        siloBuilder.Configure<ReminderOptions>(ConfigureReminderOptions);
        siloBuilder.ConfigureServices(RegisterServices);
    }

    private static void ConfigureReminderOptions(ReminderOptions options) =>
        options.MinimumReminderPeriod = TimeSpan.FromMilliseconds(50);

    private static void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(CreateRecoveryOptions());
        services.AddKeyedSingleton<IGrainStorage>(SiloBuilderExtensions.StoreName, CreateStorage);
        services.AddKeyedSingleton<IGrainStorage>(
            SiloBuilderExtensions.RelationshipStoreName,
            CreateRelationshipStorage);
    }

    private static RelationshipRecoveryOptions CreateRecoveryOptions() => new()
    {
        MaxRetryAttempts = 3,
        RetryDelay = TimeSpan.Zero,
        ReminderDueTime = TimeSpan.FromMilliseconds(100),
        ReminderPeriod = TimeSpan.FromMilliseconds(100)
    };

    private static FailingGrainStorage CreateStorage(IServiceProvider services, object? name) =>
        new(services.GetRequiredKeyedService<IGrainStorage>(InnerStore));

    private static RecordingRelationshipStorage CreateRelationshipStorage(IServiceProvider services, object? name) =>
        new(services.GetRequiredKeyedService<IGrainStorage>(InnerRelationshipStore));
}