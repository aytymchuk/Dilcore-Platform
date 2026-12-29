using Dilcore.WebApi.Client;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Errors;
using Dilcore.WebApp.Bff.PlatformApi;
using Dilcore.WebApp.Bff.Settings;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class PlatformApiExtensions
{
    public static IServiceCollection AddPlatformApi(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(PlatformApiSettings.SectionName);
        var settings = section.Get<PlatformApiSettings>() ?? new PlatformApiSettings();

        services.AddSingleton(settings);
        services.AddSingleton<ApiWarmUp>();
        services.AddSingleton<ApiAnswers>();
        services.AddTransient<UserRequestHandler>();
        AddWarmUpClient(services);
        AddTypedClients(services, settings);

        return services;
    }

    private static void AddWarmUpClient(IServiceCollection services)
    {
        var client = services.AddHttpClient(PlatformApiConstants.WarmUpClientName);
        Configure(client);
    }

    private static void AddTypedClients(IServiceCollection services, PlatformApiSettings settings)
    {
        services.AddPlatformApiClients(SetUp, AddUser);

        void SetUp(ApiSettings options)
        {
            // Without an address, ApiAddressFilter answers before a client is used.
            options.BaseUrl = settings.BaseUrl!;
            options.Timeout = PlatformApiConstants.Timeout;
            // The client would repeat commands too. The BFF repeats reads only.
            options.RetryCount = 0;
        }
    }

    private static void AddUser(IHttpClientBuilder client)
    {
        client.AddHttpMessageHandler<UserRequestHandler>();
        Configure(client);
    }

    private static void Configure(IHttpClientBuilder client)
    {
        client.ConfigurePrimaryHttpMessageHandler(CreateHandler);
        // Failed attempts are logged by the retry, and failed calls by ApiAnswers.
        client.RemoveAllLoggers();
        client.AddTransientFailureRetry();
    }

    // Handlers are shared by all users, so they must not keep cookies.
    private static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            UseProxy = false,
            UseCookies = false,
            AllowAutoRedirect = false,
            ConnectTimeout = PlatformApiConstants.ConnectTimeout
        };
    }
}