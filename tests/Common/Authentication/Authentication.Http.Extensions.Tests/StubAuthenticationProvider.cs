using Dilcore.Authentication.Http.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Dilcore.Authentication.Http.Extensions.Tests;

internal sealed class StubAuthenticationProvider(string scheme, string issuer) : IAuthenticationProvider
{
    public string Scheme { get; } = scheme;

    public string Issuer { get; } = issuer;

    public void AddScheme(AuthenticationBuilder builder, JwtBearerEvents events)
    {
    }
}