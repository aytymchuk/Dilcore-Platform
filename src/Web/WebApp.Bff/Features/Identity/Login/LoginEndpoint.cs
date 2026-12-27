using Dilcore.WebApp.Bff.Authentication;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;

namespace Dilcore.WebApp.Bff.Features.Identity.Login;

internal static class LoginEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ClerkClientSettings settings, string? returnUrl)
    {
        if (!settings.HasClient || !await IsClerkReachableAsync(context))
        {
            return Results.Redirect(RouteConstants.LoginFailed);
        }

        var properties = new AuthenticationProperties { RedirectUri = LocalReturnUrl.OrHome(returnUrl) };

        return Results.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
    }

    // Without Clerk's metadata the challenge would end in an error page with no way to retry.
    private static async Task<bool> IsClerkReachableAsync(HttpContext context)
    {
        var options = context.RequestServices.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(OpenIdConnectDefaults.AuthenticationScheme);
        try
        {
            await options.ConfigurationManager!.GetConfigurationAsync(context.RequestAborted);
            return true;
        }
        catch (InvalidOperationException ex)
        {
            var logger = context.RequestServices.GetRequiredService<ILogger<ClerkClientSettings>>();
            logger.LogIdentityProviderUnreachable(ex);
            return false;
        }
    }
}