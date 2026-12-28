using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

internal sealed class TestJwtTokenRequest
{
    public required string Issuer { get; init; }

    public string? Audience { get; init; }

    public required string TokenType { get; init; }

    public required SecurityKey SigningKey { get; init; }

    public required string Subject { get; init; }

    public IReadOnlyList<Claim> ExtraClaims { get; init; } = [];

    public DateTime Expires { get; init; } = DateTime.UtcNow.AddMinutes(TestAuthenticationConstants.ValidMinutes);
}