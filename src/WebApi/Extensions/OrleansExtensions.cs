using Azure.Data.Tables;
using Dilcore.Blueprints.Actors;
using Dilcore.Data.Actors;
using Dilcore.Identity.Actors;
using Dilcore.Authentication.Orleans.Extensions;
using Dilcore.MultiTenant.Orleans.Extensions;
using Dilcore.Tenancy.Actors;
using Dilcore.WebApi.Settings;
using Azure.Identity;
using System.Collections.Concurrent;

namespace Dilcore.WebApi.Extensions;

internal static class OrleansExtensions
{
    private static readonly ConcurrentDictionary<string, TableServiceClient> _tableServiceClients = new();

    public static IHostBuilder AddOrleansConfiguration(this IHostBuilder hostBuilder)
    {
        return hostBuilder.UseOrleans(ConfigureSilo);
    }

    private static void ConfigureSilo(HostBuilderContext context, ISiloBuilder siloBuilder)
    {
        var grainsSettings = GetGrainsSettings(context.Configuration);
        ConfigureClustering(siloBuilder, grainsSettings);
        ConfigureClusterOptions(siloBuilder, grainsSettings);
        ConfigureSiloEndpoints(siloBuilder, grainsSettings);
        RegisterGrainServices(siloBuilder);
    }

    private static GrainsSettings GetGrainsSettings(IConfiguration configuration)
    {
        return configuration
            .GetSection(nameof(GrainsSettings))
            .Get<GrainsSettings>() ?? new GrainsSettings();
    }

    private static void ConfigureClustering(ISiloBuilder siloBuilder, GrainsSettings grainsSettings)
    {
        if (!string.IsNullOrWhiteSpace(grainsSettings.StorageAccountName))
        {
            siloBuilder.UseAzureTableStorage(grainsSettings.StorageAccountName);
            return;
        }

        siloBuilder.UseLocalhostServices();
    }

    private static void ConfigureClusterOptions(ISiloBuilder siloBuilder, GrainsSettings grainsSettings)
    {
        siloBuilder.Configure<Orleans.Configuration.ClusterOptions>(ApplyClusterOptions);

        void ApplyClusterOptions(Orleans.Configuration.ClusterOptions options)
        {
            options.ClusterId = grainsSettings.ClusterId;
            options.ServiceId = grainsSettings.ServiceId;
        }
    }

    private static void ConfigureSiloEndpoints(ISiloBuilder siloBuilder, GrainsSettings grainsSettings)
    {
        siloBuilder.ConfigureEndpoints(
            siloPort: grainsSettings.SiloPort,
            gatewayPort: grainsSettings.GatewayPort);
    }

    private static void RegisterGrainServices(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddUserGrainStorage();
        siloBuilder.AddTenancyActors();
        siloBuilder.AddBlueprintsActors();
        siloBuilder.AddDataActors();
        siloBuilder.AddActivityPropagation();
        siloBuilder.AddOrleansTenantContext();
        siloBuilder.AddOrleansUserContext();
        siloBuilder.AddReminders();
    }

    private static void UseLocalhostServices(this ISiloBuilder siloBuilder)
    {
        // Use localhost clustering when Azure clustering is disabled or misconfigured
        siloBuilder.UseLocalhostClustering();

        // Use in-memory reminders for local development
        siloBuilder.UseInMemoryReminderService();
    }

    private static void UseAzureTableStorage(this ISiloBuilder siloBuilder, string storageAccountName)
    {
        var client = GetTableServiceClient(storageAccountName);

        // Azure Storage clustering with Managed Identity
        siloBuilder.UseAzureStorageClustering(ConfigureClusteringClient);
        siloBuilder.UseAzureTableReminderService(ConfigureReminderClient);

        void ConfigureClusteringClient(Orleans.Clustering.AzureStorage.AzureStorageClusteringOptions options) =>
            options.TableServiceClient = client;

        void ConfigureReminderClient(Orleans.Reminders.AzureStorage.AzureTableReminderStorageOptions options) =>
            options.TableServiceClient = client;
    }

    private static TableServiceClient GetTableServiceClient(string storageAccountName)
    {
        var serviceUri = new Uri($"https://{storageAccountName}.table.core.windows.net/");
        return new TableServiceClient(serviceUri, new DefaultAzureCredential());
    }
}