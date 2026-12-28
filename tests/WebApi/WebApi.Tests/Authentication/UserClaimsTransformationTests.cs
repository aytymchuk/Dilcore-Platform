using Dilcore.Identity.Actors.Abstractions;
using Dilcore.WebApi.Authentication;

namespace Dilcore.WebApi.Tests.Authentication;

[TestFixture]
public class UserClaimsTransformationTests
{
    private Mock<IClusterClient> _startClusterClientMock = null!;
    private Mock<ITenantContextResolver> _tenantContextResolverMock = null!;
    private Mock<ILogger<UserClaimsTransformation>> _loggerMock = null!;
    private Mock<IUserGrain> _userGrainMock = null!;
    private UserClaimsTransformation _sut = null!;

    [SetUp]
    public void Setup()
    {
        _startClusterClientMock = new Mock<IClusterClient>();
        _tenantContextResolverMock = new Mock<ITenantContextResolver>();
        _loggerMock = new Mock<ILogger<UserClaimsTransformation>>();
        _userGrainMock = new Mock<IUserGrain>();

        _startClusterClientMock.Setup(x => x.GetGrain<IUserGrain>(It.IsAny<string>(), null))
            .Returns(_userGrainMock.Object);
        _userGrainMock.Setup(x => x.GetProfileAsync()).ReturnsAsync((UserResponse?)null);
        _loggerMock.Setup(x => x.IsEnabled(LogLevel.Error)).Returns(true);

        _sut = new UserClaimsTransformation(
            _startClusterClientMock.Object,
            _tenantContextResolverMock.Object,
            _loggerMock.Object);
    }

    [Test]
    public async Task TransformAsync_ShouldReturnOriginalPrincipal_WhenUserNotAuthenticated()
    {
        // Arrange
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        result.ShouldBe(principal);
    }

    [Test]
    public async Task TransformAsync_ShouldAddTenantClaims_WhenUserHasTenants()
    {
        // Arrange
        var principal = CreateAuthenticatedPrincipal("test-user");
        SetupTenants(new TenantAccess { TenantId = "tenant1" }, new TenantAccess { TenantId = "tenant2" });

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        result.HasClaim(c => c.Type == UserConstants.TenantsClaimType && c.Value == "tenant1").ShouldBeTrue();
        result.HasClaim(c => c.Type == UserConstants.TenantsClaimType && c.Value == "tenant2").ShouldBeTrue();
    }

    [Test]
    public async Task TransformAsync_ShouldSkip_WhenAlreadyTransformed()
    {
        // Arrange
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "test-user")], "TestAuth");
        identity.AddClaim(new Claim("urn:dilcore:claims-transformed", "true", null, "urn:dilcore"));
        var principal = new ClaimsPrincipal(identity);

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        result.ShouldBe(principal);
        _startClusterClientMock.VerifyNoOtherCalls();
    }

    [Test]
    public async Task TransformAsync_WhenLoadFails_KeepsNoAccessClaimsOfTheToken()
    {
        // Arrange
        var principal = CreateClaimingPrincipal();
        _startClusterClientMock.Setup(x => x.GetGrain<IUserGrain>("test-user", null))
            .Throws(new InvalidOperationException("Cluster error"));

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        AssertNoAccessClaims(result);
        VerifyTransformationErrorLogged();
    }

    [Test]
    public async Task TransformAsync_WhenLoadFailsHalfway_KeepsNoAccessClaimsOrMarker()
    {
        // Arrange: the tenant resolver runs after the tenant claims are added
        var principal = CreateClaimingPrincipal();
        SetupTenants(new TenantAccess { TenantId = "active-tenant", Roles = [Roles.Owner] });
        ITenantContext? tenantContext = null;
        _tenantContextResolverMock.Setup(x => x.TryResolve(out tenantContext))
            .Throws(new InvalidOperationException("Tenant error"));

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        AssertNoAccessClaims(result);
        result.HasClaim(claim => claim.Type == "urn:dilcore:claims-transformed").ShouldBeFalse();
        VerifyTransformationErrorLogged();
    }

    [Test]
    public async Task TransformAsync_TokenAccessClaims_AreRemoved()
    {
        // Arrange
        var principal = CreateClaimingPrincipal();
        SetupTenants();

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        AssertNoAccessClaims(result);
    }

    [Test]
    public async Task TransformAsync_TokenMarkerClaim_DoesNotSkipTheTransformation()
    {
        // Arrange
        var principal = CreateClaimingPrincipal(new Claim("urn:dilcore:claims-transformed", "true"));
        SetupTenants();

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        AssertNoAccessClaims(result);
    }

    [Test]
    public async Task TransformAsync_OwnerOfTheCurrentTenant_AddsItsPermissions()
    {
        // Arrange
        var principal = CreateAuthenticatedPrincipal("test-user");
        SetupTenants(new TenantAccess { TenantId = "active-tenant", Roles = [Roles.Owner] });
        ResolveTenant("active-tenant");

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        PermissionsOf(result).ShouldBe(RolePermissions.For([Roles.Owner]), ignoreOrder: true);
    }

    [Test]
    public async Task TransformAsync_OwnerOfAnotherTenant_AddsNoPermissions()
    {
        // Arrange
        var principal = CreateAuthenticatedPrincipal("test-user");
        SetupTenants(new TenantAccess { TenantId = "other-tenant", Roles = [Roles.Owner] });
        ResolveTenant("active-tenant");

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        PermissionsOf(result).ShouldBeEmpty();
    }

    [Test]
    public async Task TransformAsync_ShouldAddRoleClaims_WhenTenantContextIsActive()
    {
        // Arrange
        var principal = CreateAuthenticatedPrincipal("test-user");
        SetupTenants(new TenantAccess { TenantId = "active-tenant", Roles = new HashSet<string> { "admin" } });
        ResolveTenant("active-tenant");

        // Act
        var result = await _sut.TransformAsync(principal);

        // Assert
        result.HasClaim(c => c.Type == ClaimTypes.Role && c.Value == "admin").ShouldBeTrue();
    }

    private static string ValueOf(Claim claim) => claim.Value;

    private static ClaimsPrincipal CreateClaimingPrincipal(params Claim[] extra)
    {
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, "test-user"),
            new(UserConstants.TenantsClaimType, "claimed-tenant"),
            new(ClaimTypes.Role, "Owner"),
            new("role", "Owner"),
            new("Roles", "Owner"),
            new(UserConstants.PermissionsClaimType, Permissions.WorkspaceBlueprintsManage),
            .. extra
        ];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    private static void AssertNoAccessClaims(ClaimsPrincipal principal)
    {
        principal.Claims.Where(IsAccessClaim).ShouldBeEmpty();
    }

    private static bool IsAccessClaim(Claim claim)
    {
        return claim.Type is "tenants" or "role" or "Roles" or "permissions" or ClaimTypes.Role;
    }

    private static IEnumerable<string> PermissionsOf(ClaimsPrincipal principal)
    {
        return principal.FindAll(UserConstants.PermissionsClaimType).Select(ValueOf);
    }

    private static ClaimsPrincipal CreateAuthenticatedPrincipal(string userId)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId)], "TestAuth"));
    }

    private void SetupTenants(params TenantAccess[] tenantAccess)
    {
        _userGrainMock.Setup(x => x.GetTenantsAsync()).ReturnsAsync(tenantAccess.ToList());
    }

    private void ResolveTenant(string tenantId)
    {
        var tenantContextMock = new Mock<ITenantContext>();
        tenantContextMock.Setup(x => x.Id).Returns(Guid.NewGuid());
        tenantContextMock.Setup(x => x.Name).Returns(tenantId);

        ITenantContext? outTenantContext = tenantContextMock.Object;
        _tenantContextResolverMock.Setup(x => x.TryResolve(out outTenantContext)).Returns(true);
    }

    private void VerifyTransformationErrorLogged()
    {
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error transforming claims for user")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}