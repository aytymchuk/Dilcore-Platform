using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Authentication.Http.Extensions;

internal sealed class ClerkAuthenticationProvider(ClerkSettings settings) : IAuthenticationProvider
{
    private JwtBearerEvents _events = new();

    public string Scheme => AuthenticationSchemeConstants.Clerk;

    public string Issuer => settings.Authority.TrimEnd('/');

    public void AddScheme(AuthenticationBuilder builder, JwtBearerEvents events)
    {
        _events = events;
        builder.AddJwtBearer(Scheme, Configure);
    }

    private void Configure(JwtBearerOptions options)
    {
        options.Authority = Issuer;
        options.Audience = settings.Audience;
        options.Events = _events;
        ConfigureValidation(options);
    }

    private void ConfigureValidation(JwtBearerOptions options)
    {
        options.TokenValidationParameters.ValidIssuer = Issuer;
        options.TokenValidationParameters.ValidAudience = settings.Audience;
        options.TokenValidationParameters.ValidTypes = [AuthenticationConfigurationConstants.AccessTokenType];
    }
}