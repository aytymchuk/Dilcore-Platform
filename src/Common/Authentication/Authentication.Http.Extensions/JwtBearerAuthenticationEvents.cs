using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Authentication.Http.Extensions;

internal static class JwtBearerAuthenticationEvents
{
    public static JwtBearerEvents Create()
    {
        return new JwtBearerEvents
        {
            OnAuthenticationFailed = OnAuthenticationFailedAsync,
            OnChallenge = OnChallengeAsync
        };
    }

    private static Task OnAuthenticationFailedAsync(AuthenticationFailedContext context)
    {
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<JwtBearerEvents>>();
        logger.LogAuthenticationFailed(context.Exception, context.Request.Path, context.Exception.Message);
        return Task.CompletedTask;
    }

    private static Task OnChallengeAsync(JwtBearerChallengeContext context)
    {
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<JwtBearerEvents>>();
        if (context.AuthenticateFailure != null)
        {
            logger.LogAuthenticationChallenge(
                context.Request.Path,
                context.Error ?? context.AuthenticateFailure.Message,
                context.ErrorDescription ?? "No description");
        }

        return Task.CompletedTask;
    }
}