using System.Security.Claims;
using Dilcore.Authentication.Abstractions;
using Microsoft.AspNetCore.Http;
using Moq;
using Shouldly;

namespace Dilcore.Authentication.Http.Extensions.Tests;

[TestFixture]
public class HttpUserContextProviderTests
{
    private Mock<IHttpContextAccessor> _httpContextAccessorMock = null!;
    private HttpUserContextProvider _provider = null!;

    [SetUp]
    public void SetUp()
    {
        _httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        _provider = new HttpUserContextProvider(_httpContextAccessorMock.Object);
    }

    [Test]
    public void Priority_ShouldBe100()
    {
        // Act & Assert
        _provider.Priority.ShouldBe(100);
    }

    [Test]
    public void GetUserContext_WithNoHttpContext_ReturnsNull()
    {
        // Arrange
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns((HttpContext?)null);

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void GetUserContext_WithUnauthenticatedUser_ReturnsNull()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity()); // No authentication type
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void GetUserContext_WithNoUserId_ReturnsNull()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim(ClaimTypes.Email, "test@example.com"),
            new Claim(ClaimTypes.Name, "Test User")
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void GetUserContext_WithSubClaim_ReturnsUserContext()
    {
        // Arrange
        SetupAuthenticatedContext(
            new Claim(UserConstants.SubjectClaimType, "user-123"),
            new Claim(UserConstants.EmailClaimType, "test@example.com"),
            new Claim(UserConstants.NameClaimType, "Test User"));

        // Act
        var result = _provider.GetUserContext();

        // Assert
        AssertUserContext(result, "user-123", "test@example.com", "Test User");
    }

    [Test]
    public void GetUserContext_WithUidClaim_ReturnsUserContext()
    {
        // Arrange
        SetupAuthenticatedContext(
            new Claim(UserConstants.UserIdClaimType, "user-456"),
            new Claim(ClaimTypes.Email, "test2@example.com"),
            new Claim(ClaimTypes.Name, "Test User 2"));

        // Act
        var result = _provider.GetUserContext();

        // Assert
        AssertUserContext(result, "user-456", "test2@example.com", "Test User 2");
    }

    [Test]
    public void GetUserContext_WithNameIdentifierClaim_ReturnsUserContext()
    {
        // Arrange
        SetupAuthenticatedContext(
            new Claim(ClaimTypes.NameIdentifier, "user-789"),
            new Claim(ClaimTypes.Email, "test3@example.com"),
            new Claim(ClaimTypes.Name, "Test User 3"));

        // Act
        var result = _provider.GetUserContext();

        // Assert
        AssertUserContext(result, "user-789", "test3@example.com", "Test User 3");
    }

    [Test]
    public void GetUserContext_WithOnlyUserId_ReturnsUserContextWithNullEmailAndFullName()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "user-only")
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe("user-only");
        result.Email.ShouldBeNull();
        result.FullName.ShouldBeNull();
    }

    [Test]
    public void GetUserContext_PrioritizesNameIdentifierOverSubOverUid()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim(UserConstants.SubjectClaimType, "sub-user"),
            new Claim(UserConstants.UserIdClaimType, "uid-user"),
            new Claim(ClaimTypes.NameIdentifier, "nameidentifier-user")
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe("nameidentifier-user"); // Updated expectation
    }

    [Test]
    public void GetUserContext_PrioritizesClaimsTypeEmailOverCustomEmail()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(UserConstants.EmailClaimType, "custom@example.com"),
            new Claim(ClaimTypes.Email, "standard@example.com")
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldNotBeNull();
        result.Email.ShouldBe("standard@example.com"); // Updated expectation
    }

    [Test]
    public void GetUserContext_PrioritizesClaimsTypeNameOverCustomName()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(UserConstants.NameClaimType, "Custom Name"),
            new Claim(ClaimTypes.Name, "Standard Name")
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldNotBeNull();
        result.FullName.ShouldBe("Standard Name"); // Updated expectation
    }

    [Test]
    public void GetUserContext_TokenRolesClaim_IsNotRead()
    {
        // Arrange
        SetupAuthenticatedContext(
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(ClaimTypes.Role, "Owner"),
            new Claim("roles", "Manager"));

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldNotBeNull();
        result.Roles.ShouldBe(["Owner"]);
    }

    [Test]
    public void GetUserContext_PermissionClaims_AreCollected()
    {
        // Arrange
        SetupAuthenticatedContext(
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(UserConstants.PermissionsClaimType, Permissions.WorkspaceAdminAccess));

        // Act
        var result = _provider.GetUserContext();

        // Assert
        result.ShouldNotBeNull();
        result.Permissions.ShouldBe([Permissions.WorkspaceAdminAccess]);
    }

    private void SetupAuthenticatedContext(params Claim[] claims)
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
        };
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);
    }

    private static void AssertUserContext(IUserContext? result, string id, string email, string fullName)
    {
        result.ShouldNotBeNull();
        result.Id.ShouldBe(id);
        result.Email.ShouldBe(email);
        result.FullName.ShouldBe(fullName);
    }
}