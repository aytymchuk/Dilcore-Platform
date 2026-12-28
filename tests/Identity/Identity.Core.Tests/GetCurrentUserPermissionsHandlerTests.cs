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
        var sut = new GetCurrentUserPermissionsHandler(userContext, Tenant("acme"));

        // Act
        var result = await sut.Handle(new GetCurrentUserPermissionsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Tenant.ShouldBe("acme");
        result.Value.Permissions.ShouldBe([Permissions.WorkspaceAdminAccess]);
    }

    private static ITenantContext Tenant(string name)
    {
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(x => x.Name).Returns(name);

        return tenantContext.Object;
    }
}