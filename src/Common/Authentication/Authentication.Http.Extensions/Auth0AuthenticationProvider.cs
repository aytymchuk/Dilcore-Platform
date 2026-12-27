using Auth0.AspNetCore.Authentication.Api;
using Dilcore.Authentication.Auth0;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Dilcore.Authentication.Http.Extensions;

internal sealed class Auth0AuthenticationProvider(Auth0Settings settings) : IAuthenticationProvider
{
    private JwtBearerEvents _events = new();

    public string Scheme => AuthenticationSchemeConstants.Auth0;

    public string Issuer => $"https://{settings.Domain.TrimEnd('/')}/";

    public void AddScheme(AuthenticationBuilder builder, JwtBearerEvents events)
    {
        _events = events;
        builder.AddAuth0ApiAuthentication(Scheme, Configure);
    }

    private void Configure(Auth0ApiOptions options)
    {
        options.Domain = settings.Domain;
        options.JwtBearerOptions = new JwtBearerOptions
        {
            Audience = settings.Audience,
            Events = _events
        };
    }
}