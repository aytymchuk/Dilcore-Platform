using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Dilcore.Identity.Contracts.Profile;
using Dilcore.Identity.Contracts.Register;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class AuthenticationTokenTests
{
    private JwtAuthenticationWebApplicationFactory _factory = null!;

    [OneTimeSetUp]
    public void SetUpFactory()
    {
        _factory = new JwtAuthenticationWebApplicationFactory();
    }

    [OneTimeTearDown]
    public async Task TearDownFactoryAsync()
    {
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task GetCurrentUser_ClerkWrongSignature_ReturnsUnauthorized()
    {
        // Arrange
        var token = CreateClerkToken(signingKey: TestSigningKeys.Auth0);

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentUser_UnknownIssuer_ReturnsUnauthorized()
    {
        // Arrange
        var token = TestJwtTokenBuilder.Create(CreateRequest(
            TestAuthenticationConstants.UnknownIssuer,
            TestAuthenticationConstants.Auth0Audience,
            TestAuthenticationConstants.SessionTokenType,
            TestSigningKeys.Auth0));

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentUser_ClerkExpiredToken_ReturnsUnauthorized()
    {
        // Arrange
        var token = CreateClerkToken(expires: DateTime.UtcNow.AddMinutes(TestAuthenticationConstants.ExpiredMinutes));

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentUser_ClerkOtherAudience_ReturnsUnauthorized()
    {
        // Arrange
        var token = CreateClerkToken(audience: TestAuthenticationConstants.OtherAudience);

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentUser_ClerkMissingAudience_ReturnsUnauthorized()
    {
        // Arrange
        var token = CreateClerkToken(audience: null);

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentUser_ClerkSessionToken_ReturnsUnauthorized()
    {
        // Arrange
        var token = CreateClerkToken(tokenType: TestAuthenticationConstants.SessionTokenType);

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentUser_ClerkIssuerSignedByAuth0Key_ReturnsUnauthorized()
    {
        // Arrange
        var token = CreateClerkToken(signingKey: TestSigningKeys.Auth0);

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentUser_Auth0IssuerSignedByClerkKey_ReturnsUnauthorized()
    {
        // Arrange
        var token = CreateAuth0Token(signingKey: TestSigningKeys.Clerk);

        // Act
        var response = await SendGetCurrentUserAsync(token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task RegisterAndGetCurrentUser_ValidClerkToken_ReturnsMatchingProfile()
    {
        // Arrange
        var subject = CreateSubject("clerk");
        var token = CreateClerkToken(subject: subject);

        // Act
        var profile = await RegisterAndReadProfileAsync(token, subject);

        // Assert
        AssertProfile(profile, subject);
    }

    [Test]
    public async Task RegisterAndGetCurrentUser_ValidAuth0Token_ReturnsMatchingProfile()
    {
        // Arrange
        var subject = CreateSubject("auth0");
        var token = CreateAuth0Token(subject: subject);

        // Act
        var profile = await RegisterAndReadProfileAsync(token, subject);

        // Assert
        AssertProfile(profile, subject);
    }

    [Test]
    public async Task TenantAccess_ValidClerkToken_UsesIdentityTenantsAndRoles()
    {
        // Arrange
        var subject = CreateSubject("clerk-tenant");
        var token = CreateClerkToken(subject: subject);

        // Act
        var tenant = await RegisterCreateAndReadTenantAsync(token, subject);

        // Assert
        tenant.ShouldNotBeNull();
    }

    [Test]
    public async Task TenantAccess_ValidAuth0Token_UsesIdentityTenantsAndRoles()
    {
        // Arrange
        var subject = CreateSubject("auth0-tenant");
        var token = CreateAuth0Token(subject: subject);

        // Act
        var tenant = await RegisterCreateAndReadTenantAsync(token, subject);

        // Assert
        tenant.ShouldNotBeNull();
    }

    [Test]
    public async Task EntityDefinitionWrite_TokenClaimsRolesAndPermissions_ReturnsForbidden()
    {
        // Arrange: a member whose token claims everything an owner has
        var (subject, tenant) = (CreateSubject("claims-member"), $"claims-tenant-{Guid.CreateVersion7():N}");
        await BaseIntegrationTest.SeedTenantAsync(_factory, tenant);
        await BaseIntegrationTest.SeedMemberAsync(_factory, subject, tenant, "Member");
        using var client = CreateWorkspaceClient(CreateClaimingToken(subject, tenant), tenant);

        // Act
        var response = await client.PostAsJsonAsync("/blueprints/entity-definitions", new { });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task EntityDefinitionRead_TokenClaimsMembership_ReturnsForbidden()
    {
        // Arrange: nobody stored this person as a member
        var (subject, tenant) = (CreateSubject("claims-stranger"), $"claims-tenant-{Guid.CreateVersion7():N}");
        await BaseIntegrationTest.SeedTenantAsync(_factory, tenant);
        using var client = CreateWorkspaceClient(CreateClaimingToken(subject, tenant), tenant);

        // Act
        var response = await client.GetAsync("/blueprints/entity-definitions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static string CreateClaimingToken(string subject, string tenant)
    {
        return CreateClerkToken(subject: subject, extraClaims:
        [
            new Claim("tenants", tenant),
            new Claim("roles", "Owner"),
            new Claim("role", "Owner"),
            new Claim("permissions", "workspace.blueprints.manage"),
            new Claim("urn:dilcore:claims-transformed", "true")
        ]);
    }

    private HttpClient CreateWorkspaceClient(string token, string tenant)
    {
        var client = CreateAuthorizedClient(token);
        client.DefaultRequestHeaders.Add(TenantConstants.HeaderName, tenant);
        return client;
    }

    private async Task<HttpResponseMessage> SendGetCurrentUserAsync(string token)
    {
        using var client = CreateAuthorizedClient(token);
        return await client.GetAsync("/users/me");
    }

    private async Task<UserDto> RegisterAndReadProfileAsync(string token, string subject)
    {
        using var client = CreateAuthorizedClient(token);
        await RegisterAsync(client, subject);
        return await ReadProfileAsync(client);
    }

    private async Task<TenantDto> RegisterCreateAndReadTenantAsync(string token, string subject)
    {
        using var client = CreateAuthorizedClient(token);
        await RegisterAsync(client, subject);
        var created = await CreateTenantAsync(client);
        return await ReadCurrentTenantAsync(client, created.SystemName);
    }

    private HttpClient CreateAuthorizedClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task RegisterAsync(HttpClient client, string subject)
    {
        var request = new RegisterUserDto($"{subject}@example.com", "Test", "User");
        var response = await client.PostAsJsonAsync("/users/register", request);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<UserDto> ReadProfileAsync(HttpClient client)
    {
        var profile = await client.GetFromJsonAsync<UserDto>("/users/me");
        profile.ShouldNotBeNull();
        return profile;
    }

    private static async Task<TenantDto> CreateTenantAsync(HttpClient client)
    {
        var request = new CreateTenantDto { Name = $"Token Tenant {Guid.CreateVersion7():N}", Description = "Auth token test" };
        var response = await client.PostAsJsonAsync("/tenants", request);
        response.EnsureSuccessStatusCode();
        var tenant = await response.Content.ReadFromJsonAsync<TenantDto>();
        tenant.ShouldNotBeNull();
        return tenant;
    }

    private static async Task<TenantDto> ReadCurrentTenantAsync(HttpClient client, string tenantName)
    {
        client.DefaultRequestHeaders.Add(TenantConstants.HeaderName, tenantName);
        var tenant = await client.GetFromJsonAsync<TenantDto>("/tenants/current");
        tenant.ShouldNotBeNull();
        tenant.SystemName.ShouldBe(tenantName);
        return tenant;
    }

    private static void AssertProfile(UserDto profile, string subject)
    {
        profile.Email.ShouldBe($"{subject}@example.com");
        profile.FirstName.ShouldBe("Test");
        profile.LastName.ShouldBe("User");
    }

    private static string CreateClerkToken(
        string? subject = null,
        string? audience = TestAuthenticationConstants.ClerkAudience,
        string tokenType = TestAuthenticationConstants.AccessTokenType,
        Microsoft.IdentityModel.Tokens.SecurityKey? signingKey = null,
        DateTime? expires = null,
        IReadOnlyList<Claim>? extraClaims = null)
    {
        return TestJwtTokenBuilder.Create(CreateRequest(
            TestAuthenticationConstants.ClerkIssuer,
            audience,
            tokenType,
            signingKey ?? TestSigningKeys.Clerk,
            subject,
            expires,
            extraClaims));
    }

    private static string CreateAuth0Token(
        string? subject = null,
        Microsoft.IdentityModel.Tokens.SecurityKey? signingKey = null)
    {
        return TestJwtTokenBuilder.Create(CreateRequest(
            TestAuthenticationConstants.Auth0Issuer,
            TestAuthenticationConstants.Auth0Audience,
            TestAuthenticationConstants.SessionTokenType,
            signingKey ?? TestSigningKeys.Auth0,
            subject));
    }

    private static TestJwtTokenRequest CreateRequest(
        string issuer,
        string? audience,
        string tokenType,
        Microsoft.IdentityModel.Tokens.SecurityKey signingKey,
        string? subject = null,
        DateTime? expires = null,
        IReadOnlyList<Claim>? extraClaims = null)
    {
        return new TestJwtTokenRequest
        {
            Issuer = issuer,
            Audience = audience,
            TokenType = tokenType,
            SigningKey = signingKey,
            Subject = subject ?? CreateSubject("user"),
            ExtraClaims = extraClaims ?? [],
            Expires = expires ?? DateTime.UtcNow.AddMinutes(TestAuthenticationConstants.ValidMinutes)
        };
    }

    private static string CreateSubject(string prefix)
    {
        return $"{prefix}-{Guid.CreateVersion7():N}";
    }
}