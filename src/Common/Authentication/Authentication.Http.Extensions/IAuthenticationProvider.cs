using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Dilcore.Authentication.Http.Extensions;

internal interface IAuthenticationProvider
{
    string Scheme { get; }

    string Issuer { get; }

    void AddScheme(AuthenticationBuilder builder, JwtBearerEvents events);
}