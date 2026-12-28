using Dilcore.WebApp.Bff.Authentication;
using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>
/// Starts the APIs that scaled to zero before the user needs them. Any answer will do, so the request
/// carries no credentials, and nobody waits for it.
/// </summary>
internal sealed class ApiWarmUp(IHttpClientFactory clients, IEnumerable<BackendApi> apis, ILogger<ApiWarmUp> logger)
{
    public void Start()
    {
        foreach (var api in apis)
        {
            Start(api);
        }
    }

    private void Start(BackendApi api)
    {
        if (api.BaseUrl is { } baseUrl)
        {
            _ = PingAsync(api.ClientName, baseUrl);
        }
    }

    private async Task PingAsync(string clientName, Uri baseUrl)
    {
        try
        {
            using var client = clients.CreateClient(clientName);
            client.Timeout = ProxyConstants.ActivityTimeout;
            using var response = await client.GetAsync(baseUrl);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogApiWarmUpError(ex);
        }
    }
}