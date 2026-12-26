using System.Text.Json;
using Azure.Data.AppConfiguration;
using Azure.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Dilcore.Configuration.AspNetCore;

public static class ConfigurationBuilderExtensions
{
    public static void AddAppConfiguration(this WebApplicationBuilder builder)
    {
        var env = builder.Environment;

        // 1. Environment Variables
        builder.Configuration.AddEnvironmentVariables();

        // 2. User Secrets (if development env)
        AddDevelopmentUserSecrets(builder, env);

        // 3. App Settings
        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        builder.Configuration.AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true, reloadOnChange: true);

        // 4. Azure App Config
        builder.LoadAzureAppConfiguration();
    }

    private static void AddDevelopmentUserSecrets(WebApplicationBuilder builder, IHostEnvironment env)
    {
        if (!env.IsDevelopment())
        {
            return;
        }

        TryAddUserSecrets(builder);
    }

    private static void TryAddUserSecrets(WebApplicationBuilder builder)
    {
        try
        {
            AddUserSecretsIfEntryAssemblyExists(builder);
        }
        catch (Exception ex)
        {
            LogUserSecretsLoadFailure(ex);
        }
    }

    private static void AddUserSecretsIfEntryAssemblyExists(WebApplicationBuilder builder)
    {
        var entryAssembly = System.Reflection.Assembly.GetEntryAssembly();
        if (entryAssembly != null)
        {
            builder.Configuration.AddUserSecrets(entryAssembly, optional: true);
        }
    }

    private static void LogUserSecretsLoadFailure(Exception ex)
    {
        // Log warning but don't fail startup just for user secrets
        using var loggerFactory = LoggerFactory.Create(AddConsoleLogging);
        var logger = loggerFactory.CreateLogger(typeof(ConfigurationBuilderExtensions));
        logger.LogWarning(ex, "Failed to load User Secrets.");
    }

    private static void LoadAzureAppConfiguration(this WebApplicationBuilder builder)
    {
        var env = builder.Environment;
        var appConfigEndpoint = builder.Configuration[Constants.AppConfigEndpointKey];

        if (string.IsNullOrEmpty(appConfigEndpoint))
        {
            return;
        }

        TryLoadAzureAppConfiguration(builder, env, appConfigEndpoint);
    }

    private static void TryLoadAzureAppConfiguration(
        WebApplicationBuilder builder,
        IHostEnvironment env,
        string appConfigEndpoint)
    {
        try
        {
            LoadAzureAppConfigurationCore(builder, env, appConfigEndpoint);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to load Azure App Configuration from endpoint '{appConfigEndpoint}'.", ex);
        }
    }

    private static void LoadAzureAppConfigurationCore(
        WebApplicationBuilder builder,
        IHostEnvironment env,
        string appConfigEndpoint)
    {
        var credential = new DefaultAzureCredential();
        var client = new ConfigurationClient(new Uri(appConfigEndpoint), credential);

        // We fetch exactly two JSON configurations, both specifically labeled for the current environment.
        // Order is important: Shared first, then App-specific for precedence.
        var keysToFetch = new[] { Constants.SharedKey, env.ApplicationName };
        var allConfigData = new Dictionary<string, string?>();

        // Create a short-lived logger for this operation
        using var loggerFactory = LoggerFactory.Create(AddConsoleLogging);
        var logger = loggerFactory.CreateLogger(typeof(ConfigurationBuilderExtensions));

        FetchConfigurationKeys(client, keysToFetch, env.EnvironmentName, allConfigData, logger);
        AddFetchedConfiguration(builder, allConfigData);
    }

    private static void FetchConfigurationKeys(
        ConfigurationClient client,
        string[] keysToFetch,
        string environmentName,
        Dictionary<string, string?> allConfigData,
        ILogger logger)
    {
        foreach (var key in keysToFetch)
        {
            TryFetchConfigurationKey(client, key, environmentName, allConfigData, logger);
        }
    }

    private static void TryFetchConfigurationKey(
        ConfigurationClient client,
        string key,
        string environmentName,
        Dictionary<string, string?> allConfigData,
        ILogger logger)
    {
        try
        {
            MergeConfigurationSetting(client, key, environmentName, allConfigData);
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            // Configuration is optional, skip if not found
            logger.LogOptionalConfigurationNotFound(ex, key);
        }
    }

    private static void MergeConfigurationSetting(
        ConfigurationClient client,
        string key,
        string environmentName,
        Dictionary<string, string?> allConfigData)
    {
        var setting = client.GetConfigurationSetting(key, label: environmentName);
        if (setting?.Value != null && !string.IsNullOrEmpty(setting.Value.Value))
        {
            MergeParsedJson(allConfigData, setting.Value.Value);
        }
    }

    private static void MergeParsedJson(Dictionary<string, string?> allConfigData, string json)
    {
        var kvps = ParseJson(json);
        foreach (var kvp in kvps)
        {
            allConfigData[kvp.Key] = kvp.Value;
        }
    }

    private static void AddFetchedConfiguration(WebApplicationBuilder builder, Dictionary<string, string?> allConfigData)
    {
        if (allConfigData.Count > 0)
        {
            builder.Configuration.AddInMemoryCollection(allConfigData);
        }
    }

    private static Dictionary<string, string?> ParseJson(string json)
    {
        var data = new Dictionary<string, string?>();
        using var jsonDocument = JsonDocument.Parse(json);
        FlattenElement(jsonDocument.RootElement, data, string.Empty);
        return data;
    }

    private static void FlattenElement(JsonElement element, Dictionary<string, string?> data, string prefix)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                FlattenObject(element, data, prefix);
                break;
            case JsonValueKind.Array:
                FlattenArray(element, data, prefix);
                break;
            default:
                data[prefix] = element.ToString();
                break;
        }
    }

    private static void FlattenObject(JsonElement element, Dictionary<string, string?> data, string prefix)
    {
        foreach (var property in element.EnumerateObject())
        {
            FlattenObjectProperty(property, data, prefix);
        }
    }

    private static void FlattenObjectProperty(JsonProperty property, Dictionary<string, string?> data, string prefix)
    {
        var key = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}:{property.Name}";
        FlattenElement(property.Value, data, key);
    }

    private static void FlattenArray(JsonElement element, Dictionary<string, string?> data, string prefix)
    {
        int index = 0;
        foreach (var item in element.EnumerateArray())
        {
            FlattenArrayItem(item, data, prefix, index);
            index++;
        }
    }

    private static void FlattenArrayItem(JsonElement item, Dictionary<string, string?> data, string prefix, int index)
    {
        var key = $"{prefix}:{index}";
        FlattenElement(item, data, key);
    }

    private static void AddConsoleLogging(ILoggingBuilder logging)
    {
        logging.AddConsole();
    }
}
