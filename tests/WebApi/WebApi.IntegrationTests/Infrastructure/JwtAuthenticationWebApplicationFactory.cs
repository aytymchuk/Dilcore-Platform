using Dilcore.Authentication.Http.Extensions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

public class JwtAuthenticationWebApplicationFactory : CustomWebApplicationFactory
{
    protected override void ConfigureAuthentication(IServiceCollection services)
    {
        services.PostConfigure<JwtBearerOptions>(AuthenticationSchemeConstants.Auth0, ConfigureAuth0);
        services.PostConfigure<JwtBearerOptions>(AuthenticationSchemeConstants.Clerk, ConfigureClerk);
    }

    private static void ConfigureAuth0(JwtBearerOptions options)
    {
        ConfigureStaticBearer(options, TestAuthenticationConstants.Auth0Issuer, TestSigningKeys.Auth0);
    }

    private static void ConfigureClerk(JwtBearerOptions options)
    {
        ConfigureStaticBearer(options, TestAuthenticationConstants.ClerkIssuer, TestSigningKeys.Clerk);
    }

    private static void ConfigureStaticBearer(JwtBearerOptions options, string issuer, SecurityKey signingKey)
    {
        options.Authority = string.Empty;
        options.MetadataAddress = string.Empty;
        options.RequireHttpsMetadata = false;
        options.ConfigurationManager = CreateStaticConfiguration();
        options.TokenValidationParameters.IssuerSigningKey = signingKey;
        options.TokenValidationParameters.ValidIssuer = issuer;
        options.TokenValidationParameters.ValidateIssuerSigningKey = true;
    }

    private static StaticConfigurationManager<OpenIdConnectConfiguration> CreateStaticConfiguration()
    {
        return new StaticConfigurationManager<OpenIdConnectConfiguration>(new OpenIdConnectConfiguration());
    }
}