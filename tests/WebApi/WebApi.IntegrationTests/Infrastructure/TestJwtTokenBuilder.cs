using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

internal static class TestJwtTokenBuilder
{
    public static string Create(TestJwtTokenRequest request)
    {
        var token = CreateToken(request);
        token.Header["typ"] = request.TokenType;
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static JwtSecurityToken CreateToken(TestJwtTokenRequest request)
    {
        return new JwtSecurityToken(
            request.Issuer,
            request.Audience,
            [new Claim("sub", request.Subject), .. request.ExtraClaims],
            expires: request.Expires,
            signingCredentials: CreateCredentials(request.SigningKey));
    }

    private static SigningCredentials CreateCredentials(SecurityKey signingKey)
    {
        return new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256);
    }
}