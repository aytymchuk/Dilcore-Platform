using Dilcore.Authentication.Abstractions.Exceptions;
using Dilcore.WebApi.Middleware;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApi.Tests.Middleware;

[TestFixture]
public class UserTenantAuthorizeMiddlewareTests
{
    private Mock<ILogger<UserTenantAuthorizeMiddleware>> _loggerMock = null!;
    private Mock<RequestDelegate> _nextMock = null!;
    private Mock<ITenantContextResolver> _resolverMock = null!;
    private UserTenantAuthorizeMiddleware _sut = null!;

    [SetUp]
    public void Setup()
    {
        _loggerMock = new Mock<ILogger<UserTenantAuthorizeMiddleware>>();
        _nextMock = new Mock<RequestDelegate>();
        _resolverMock = new Mock<ITenantContextResolver>();
        _sut = new UserTenantAuthorizeMiddleware(_loggerMock.Object, _resolverMock.Object);
    }

    [Test]
    public async Task InvokeAsync_ShouldCallNext_WhenNoTenantContext()
    {
        // Arrange
        var context = CreateContext();
        ResolveMissingTenant();

        // Act
        await _sut.InvokeAsync(context, _nextMock.Object);

        // Assert
        _nextMock.Verify(x => x(context), Times.Once);
    }

    [Test]
    public async Task InvokeAsync_ShouldCallNext_WhenUserNotAuthenticated()
    {
        // Arrange
        var context = CreateContext();
        ResolveTenant("tenant1");

        // Act
        await _sut.InvokeAsync(context, _nextMock.Object);

        // Assert
        _nextMock.Verify(x => x(context), Times.Once);
    }

    [Test]
    public async Task InvokeAsync_ShouldCallNext_WhenUserAuthorizedForTenant()
    {
        // Arrange
        var tenantId = "tenant1";
        var context = CreateContext(CreateUser(tenantId, "tenants"));
        ResolveTenant(tenantId);

        // Act
        await _sut.InvokeAsync(context, _nextMock.Object);

        // Assert
        _nextMock.Verify(x => x(context), Times.Once);
    }

    [Test]
    public async Task InvokeAsync_ShouldReturnForbidden_WhenUserNotAuthorizedForTenant()
    {
        // Arrange
        var tenantId = "tenant1";
        var context = CreateContext(CreateUser("other-tenant", UserConstants.TenantsClaimType));
        ResolveTenant(tenantId);

        // Act
        var ex = await Should.ThrowAsync<ForbiddenException>(InvokeUnauthorizedAsync);
        Task InvokeUnauthorizedAsync() => _sut.InvokeAsync(context, _nextMock.Object);

        // Assert
        ex.Message.ShouldBe("Access to tenant is forbidden.");
        _nextMock.Verify(x => x(context), Times.Never);
    }

    [Test]
    public async Task InvokeAsync_ShouldReturnForbidden_WhenRequestedTenantDoesNotExist()
    {
        // Arrange
        var context = CreateContext(CreateUser("tenant1", UserConstants.TenantsClaimType));
        context.Request.Headers[TenantConstants.HeaderName] = "no-such-tenant";
        ResolveMissingTenant();

        // Act
        await Should.ThrowAsync<ForbiddenException>(InvokeUnknownAsync);
        Task InvokeUnknownAsync() => _sut.InvokeAsync(context, _nextMock.Object);

        // Assert
        _nextMock.Verify(x => x(context), Times.Never);
    }

    private static DefaultHttpContext CreateContext(ClaimsPrincipal? user = null)
    {
        var context = new DefaultHttpContext();
        SetEndpoint(context);
        if (user is not null)
        {
            context.User = user;
        }

        return context;
    }

    private static void SetEndpoint(HttpContext context)
    {
        var endpoint = new Endpoint(null, new EndpointMetadataCollection(), "TestEndpoint");
        context.SetEndpoint(endpoint);
    }

    private static ClaimsPrincipal CreateUser(string tenantId, string claimType)
    {
        return new ClaimsPrincipal(new ClaimsIdentity([new Claim(claimType, tenantId)], "TestAuth"));
    }

    private void ResolveMissingTenant()
    {
        ITenantContext? nullContext = null;
        _resolverMock.Setup(x => x.TryResolve(out nullContext)).Returns(false);
    }

    private void ResolveTenant(string tenantId)
    {
        var tenantContextMock = new Mock<ITenantContext>();
        tenantContextMock.Setup(x => x.Id).Returns(Guid.NewGuid());
        tenantContextMock.Setup(x => x.StorageIdentifier).Returns(tenantId);
        tenantContextMock.Setup(x => x.Name).Returns(tenantId);

        ITenantContext? outContext = tenantContextMock.Object;
        _resolverMock.Setup(x => x.TryResolve(out outContext)).Returns(true);
    }
}