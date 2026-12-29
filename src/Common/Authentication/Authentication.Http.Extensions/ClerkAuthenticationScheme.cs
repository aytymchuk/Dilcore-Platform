using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Dilcore.Authentication.Http.Extensions;

internal sealed class ClerkAuthenticationScheme(ClerkSettings settings, JwtBearerEvents events)
{
    private string Issuer => settings.Authority.TrimEnd('/');

    public void Configure(JwtBearerOptions options)
    {
        options.Authority = Issuer;
        options.Audience = settings.Audience;
        options.Events = events;
        ConfigureValidation(options);
    }

    private void ConfigureValidation(JwtBearerOptions options)
    {
        options.TokenValidationParameters.ValidIssuer = Issuer;
        options.TokenValidationParameters.ValidAudience = settings.Audience;
        options.TokenValidationParameters.ValidTypes = [AuthenticationConfigurationConstants.AccessTokenType];
    }
}