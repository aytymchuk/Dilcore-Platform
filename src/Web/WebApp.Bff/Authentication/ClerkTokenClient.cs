using System.Text.Json;
using Dilcore.WebApp.Bff.Constants;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Dilcore.WebApp.Bff.Authentication;

/// <summary>Exchanges a refresh token. The OpenID Connect handler does not refresh tokens itself.</summary>
internal sealed class ClerkTokenClient(
    IOptionsMonitor<OpenIdConnectOptions> options,
    ILogger<ClerkTokenClient> logger)
{
    /// <summary>
    /// Returns null when the token could not be replaced. The request's cancellation is not passed on:
    /// Clerk replaces the refresh token on use, so an abandoned answer would lose the session.
    /// </summary>
    public async Task<TokenResponse?> RefreshAsync(string refreshToken)
    {
        try
        {
            return await SendAsync(refreshToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
            or JsonException or InvalidOperationException or IOException)
        {
            logger.LogTokenRefreshError(ex);
            return null;
        }
    }

    private async Task<TokenResponse?> SendAsync(string refreshToken)
    {
        var client = options.Get(OpenIdConnectDefaults.AuthenticationScheme);
        var configuration = await client.ConfigurationManager!.GetConfigurationAsync(CancellationToken.None);
        using var content = new FormUrlEncodedContent(RefreshForm(client, refreshToken));

        using var response = await client.Backchannel.PostAsync(configuration.TokenEndpoint, content);
        if (response.IsSuccessStatusCode)
        {
            return await ReadTokensAsync(response);
        }

        logger.LogTokenRefreshRejected((int)response.StatusCode);

        return null;
    }

    private static async Task<TokenResponse?> ReadTokensAsync(HttpResponseMessage response)
    {
        var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>();

        return string.IsNullOrEmpty(tokens?.AccessToken) ? null : tokens;
    }

    private static Dictionary<string, string> RefreshForm(OpenIdConnectOptions client, string refreshToken)
    {
        return new Dictionary<string, string>
        {
            [OpenIdConnectParameterNames.GrantType] = AuthenticationConstants.RefreshToken,
            [AuthenticationConstants.RefreshToken] = refreshToken,
            [OpenIdConnectParameterNames.ClientId] = client.ClientId!,
            [OpenIdConnectParameterNames.ClientSecret] = client.ClientSecret!,
            [OpenIdConnectParameterNames.Resource] = client.Resource!
        };
    }
}