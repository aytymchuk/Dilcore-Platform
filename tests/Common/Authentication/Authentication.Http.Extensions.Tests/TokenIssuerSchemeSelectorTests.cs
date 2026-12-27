using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace Dilcore.Authentication.Http.Extensions.Tests;

[TestFixture]
public class TokenIssuerSchemeSelectorTests
{
    private const string Auth0Scheme = "Auth0";
    private const string ClerkScheme = "Clerk";
    private const string Auth0Issuer = "https://test.auth0.com/";
    private const string ClerkIssuer = "https://clerk.example.com";

    private TokenIssuerSchemeSelector _selector = null!;

    [SetUp]
    public void SetUp()
    {
        _selector = new TokenIssuerSchemeSelector(
        [
            new StubAuthenticationProvider(Auth0Scheme, Auth0Issuer),
            new StubAuthenticationProvider(ClerkScheme, ClerkIssuer)
        ]);
    }

    [Test]
    public void Select_Auth0Issuer_ReturnsAuth0Scheme()
    {
        // Arrange
        var context = CreateContext(CreateToken(Auth0Issuer));

        // Act
        var scheme = _selector.Select(context);

        // Assert
        scheme.ShouldBe(Auth0Scheme);
    }

    [Test]
    public void Select_ClerkIssuer_ReturnsClerkScheme()
    {
        // Arrange
        var context = CreateContext(CreateToken(ClerkIssuer));

        // Act
        var scheme = _selector.Select(context);

        // Assert
        scheme.ShouldBe(ClerkScheme);
    }

    [Test]
    public void Select_UnknownIssuer_ReturnsFallbackScheme()
    {
        // Arrange
        var context = CreateContext(CreateToken("https://unknown.example.com"));

        // Act
        var scheme = _selector.Select(context);

        // Assert
        scheme.ShouldBe(Auth0Scheme);
    }

    [Test]
    public void Select_MalformedToken_ReturnsFallbackScheme()
    {
        // Arrange
        var context = CreateContext("not-a-jwt");

        // Act
        var scheme = _selector.Select(context);

        // Assert
        scheme.ShouldBe(Auth0Scheme);
    }

    [Test]
    public void Select_NoAuthorizationHeader_ReturnsFallbackScheme()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act
        var scheme = _selector.Select(context);

        // Assert
        scheme.ShouldBe(Auth0Scheme);
    }

    private static DefaultHttpContext CreateContext(string token)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = $"Bearer {token}";
        return context;
    }

    private static string CreateToken(string issuer)
    {
        var token = new JwtSecurityToken(issuer, claims: [new Claim("sub", "user-1")]);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}