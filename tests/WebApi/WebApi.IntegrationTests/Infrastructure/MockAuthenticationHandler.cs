using System.Security.Claims;
using System.Text.Encodings.Web;
using Dilcore.Authentication.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

public class MockAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly FakeUser _fakeUser;

    public MockAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        FakeUser fakeUser)
        : base(options, logger, encoder)
    {
        _fakeUser = fakeUser;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (IsUnauthorized())
        {
            return Task.FromResult(AuthenticateResult.Fail(
                "Unauthorized via test header or FakeUser.IsAuthenticated = false"));
        }

        return Task.FromResult(AuthenticateResult.Success(CreateTicket()));
    }

    private bool IsUnauthorized()
    {
        return Request.Headers.ContainsKey("X-Test-Unauthorized") || !_fakeUser.IsAuthenticated;
    }

    private AuthenticationTicket CreateTicket()
    {
        var identity = new ClaimsIdentity(BuildClaims(), "Test");
        var principal = new ClaimsPrincipal(identity);
        return new AuthenticationTicket(principal, "Test");
    }

    private List<Claim> BuildClaims()
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, _fakeUser.UserId),
            new Claim(UserConstants.TenantsClaimType, _fakeUser.TenantId)
        };

        AddNameClaim(claims);
        AddEmailClaim(claims);
        return claims;
    }

    private void AddNameClaim(List<Claim> claims)
    {
        var displayName = ResolveDisplayName();
        if (displayName is null)
        {
            return;
        }

        claims.Add(new Claim(ClaimTypes.Name, displayName));
    }

    private string? ResolveDisplayName()
    {
        if (HasFullName())
        {
            return $"{_fakeUser.FirstName} {_fakeUser.LastName}";
        }

        return _fakeUser.Name;
    }

    private bool HasFullName()
    {
        return _fakeUser.FirstName != null && _fakeUser.LastName != null;
    }

    private void AddEmailClaim(List<Claim> claims)
    {
        if (_fakeUser.Email is null)
        {
            return;
        }

        claims.Add(new Claim(ClaimTypes.Email, _fakeUser.Email));
    }
}
