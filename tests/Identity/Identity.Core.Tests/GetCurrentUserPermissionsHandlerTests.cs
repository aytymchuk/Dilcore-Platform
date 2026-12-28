using Dilcore.Identity.Core.Features.GetPermissions;
using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Identity.Core.Tests;

[TestFixture]
public class GetCurrentUserPermissionsHandlerTests
{
    [Test]
    public async Task Handle_CurrentTenant_ReturnsItsNameAndTheUsersPermissions()
    {
        // Arrange
        var userContext = new UserContext("user", null, null, ["acme"], [], [Permissions.WorkspaceAdminAccess]);
        var sut = new GetCurrentUserPermissionsHandler(ResolveUser(userContext), ResolveTenant("acme"));

        // Act
        var result = await sut.Handle(new GetCurrentUserPermissionsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Tenant.ShouldBe("acme");
        result.Value.Permissions.ShouldBe([Permissions.WorkspaceAdminAccess]);
    }

    private static IUserContextResolver ResolveUser(IUserContext userContext)
    {
        var resolver = new Mock<IUserContextResolver>();
        resolver.Setup(x => x.Resolve()).Returns(userContext);

        return resolver.Object;
    }

    private static ITenantContextResolver ResolveTenant(string name)
    {
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(x => x.Name).Returns(name);
        var resolver = new Mock<ITenantContextResolver>();
        resolver.Setup(x => x.Resolve()).Returns(tenantContext.Object);

        return resolver.Object;
    }
}