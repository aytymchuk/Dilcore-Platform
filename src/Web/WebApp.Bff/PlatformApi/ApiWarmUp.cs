using Dilcore.WebApp.Bff.Authentication;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Settings;

namespace Dilcore.WebApp.Bff.PlatformApi;

/// <summary>
/// Starts an API that scaled to zero before the user needs it. Any answer will do, so the request
/// carries no credentials, and nobody waits for it.
/// </summary>
internal sealed class ApiWarmUp(IHttpClientFactory clients, PlatformApiSettings settings, ILogger<ApiWarmUp> logger)
{
    public void Start()
    {
        if (settings.BaseUrl is { } baseUrl)
        {
            _ = PingAsync(baseUrl);
        }
    }

    private async Task PingAsync(Uri baseUrl)
    {
        try
        {
            using var client = clients.CreateClient(PlatformApiConstants.WarmUpClientName);
            client.Timeout = PlatformApiConstants.Timeout;
            using var response = await client.GetAsync(baseUrl);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogApiWarmUpError(ex);
        }
    }
}