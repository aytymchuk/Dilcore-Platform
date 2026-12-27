using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;

namespace Dilcore.Authentication.Http.Extensions;

internal sealed class TokenIssuerSchemeSelector
{
    private readonly IReadOnlyList<IAuthenticationProvider> _providers;
    private readonly string _fallbackScheme;
    private readonly JwtSecurityTokenHandler _tokenHandler = new();

    public TokenIssuerSchemeSelector(IReadOnlyList<IAuthenticationProvider> providers)
    {
        _providers = providers;
        _fallbackScheme = providers[0].Scheme;
    }

    public string Select(HttpContext context)
    {
        var issuer = ReadIssuer(context);
        return MatchScheme(issuer);
    }

    private string MatchScheme(string? issuer)
    {
        if (string.IsNullOrEmpty(issuer))
        {
            return _fallbackScheme;
        }

        var provider = _providers.FirstOrDefault(candidate => HasIssuer(candidate, issuer));
        return provider?.Scheme ?? _fallbackScheme;
    }

    private static bool HasIssuer(IAuthenticationProvider provider, string issuer)
    {
        return string.Equals(provider.Issuer, issuer, StringComparison.Ordinal);
    }

    private string? ReadIssuer(HttpContext context)
    {
        var token = ReadBearerToken(context);
        if (token is null || !_tokenHandler.CanReadToken(token))
        {
            return null;
        }

        return ReadIssuerFromToken(token);
    }

    private string? ReadIssuerFromToken(string token)
    {
        try
        {
            return _tokenHandler.ReadJwtToken(token).Issuer;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string? ReadBearerToken(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith(AuthenticationConfigurationConstants.BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return header[AuthenticationConfigurationConstants.BearerPrefix.Length..].Trim();
    }
}