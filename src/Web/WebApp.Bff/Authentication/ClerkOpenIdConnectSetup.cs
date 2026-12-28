using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Dilcore.WebApp.Bff.Authentication;

internal static class ClerkOpenIdConnectSetup
{
    public static void Configure(OpenIdConnectOptions options, ClerkClientSettings settings)
    {
        options.Authority = settings.Authority;
        options.ClientId = settings.ClientId;
        options.ClientSecret = settings.ClientSecret;
        options.Resource = settings.Audience;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.ResponseMode = OpenIdConnectResponseMode.Query;
        options.SaveTokens = true;
        options.MapInboundClaims = false;

        AddScopes(options);
        AddEvents(options.Events);
    }

    private static void AddScopes(OpenIdConnectOptions options)
    {
        options.Scope.Clear();
        foreach (var scope in AuthenticationConstants.Scopes)
        {
            options.Scope.Add(scope);
        }
    }

    private static void AddEvents(OpenIdConnectEvents events)
    {
        events.OnRemoteFailure = ShowFailurePageAsync;
        events.OnRedirectToIdentityProviderForSignOut = PrepareSignOutAsync;
        events.OnSignedOutCallbackRedirect = ReturnToAppAsync;
    }

    // Covers a cancelled sign-in as well as a failed one.
    private static Task ShowFailurePageAsync(RemoteFailureContext context)
    {
        context.Response.Redirect(RouteConstants.LoginFailed);
        context.HandleResponse();

        return Task.CompletedTask;
    }

    // Clerk refuses a post-logout address without the client it belongs to. The ID token holds the
    // user's name and email, so it stays out of the browser's address.
    private static Task PrepareSignOutAsync(RedirectContext context)
    {
        context.ProtocolMessage.ClientId = context.Options.ClientId;
        context.ProtocolMessage.IdTokenHint = null;
        return Task.CompletedTask;
    }

    // The handler's own return address is in the state, and without it the answer is an empty 200.
    private static Task ReturnToAppAsync(RemoteSignOutContext context)
    {
        context.Response.Redirect(RouteConstants.Home);
        context.HandleResponse();

        return Task.CompletedTask;
    }
}