using Dilcore.WebApi.Client.Clients;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Polly;
using Polly.Extensions.Http;
using Refit;

namespace Dilcore.WebApi.Client;

/// <summary>
/// Extension methods for registering Platform API clients with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Platform API clients to the service collection.
    /// Registers <see cref="IIdentityClient"/>, <see cref="ITenancyClient"/>,
    /// <see cref="IBlueprintsClient"/>, and <see cref="IDataClient"/> as independent Refit services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureOptions">Action to configure client options.</param>
    /// <param name="configureClient">Optional action to configure all HTTP client builders (e.g., add delegating handlers).</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddPlatformApiClients(
        this IServiceCollection services,
        Action<ApiSettings> configureOptions,
        Action<IHttpClientBuilder>? configureClient = null)
    {
        // Create options instance directly
        var options = new ApiSettings();
        configureOptions(options);

        // Register all clients
        RegisterRefitClient<IIdentityClient>(services, options, configureClient);
        RegisterRefitClient<ITenancyClient>(services, options, configureClient);
        RegisterRefitClient<IBlueprintsClient>(services, options, configureClient);
        RegisterRefitClient<IDataClient>(services, options, configureClient, CreateDataRefitSettings());

        return services;
    }

    /// <summary>
    /// The settings of <see cref="IDataClient"/>, for one that is made without this registration.
    /// </summary>
    public static RefitSettings CreateDataRefitSettings() =>
        new(new NewtonsoftJsonContentSerializer(new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal
        }));

    /// <summary>
    /// Registers a Refit client with common configuration.
    /// </summary>
    private static void RegisterRefitClient<TClient>(
        IServiceCollection services,
        ApiSettings options,
        Action<IHttpClientBuilder>? configureClient,
        RefitSettings? settings = null)
        where TClient : class
    {
        var builder = services
            .AddRefitClient<TClient>(settings)
            .ConfigureHttpClient(ConfigureClient)
            .AddPolicyHandler(GetRetryPolicy(options));

        configureClient?.Invoke(builder);

        void ConfigureClient(HttpClient client)
        {
            client.BaseAddress = options.BaseUrl;
            client.Timeout = options.Timeout;
        }
    }

    /// <summary>
    /// Creates a Polly retry policy for handling transient HTTP errors.
    /// </summary>
    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(ApiSettings options)
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError() // Handles 5xx and 408
            .WaitAndRetryAsync(
                retryCount: options.RetryCount,
                sleepDurationProvider: GetRetryDelay);

        TimeSpan GetRetryDelay(int retryAttempt) =>
            TimeSpan.FromSeconds(options.RetryDelaySeconds * Math.Pow(2, retryAttempt));
    }
}