using Dilcore.Authentication.Abstractions;
using Shouldly;

namespace Dilcore.Authentication.Http.Extensions.Tests;

[TestFixture]
public class RolePermissionsTests
{
    [Test]
    public void For_Owner_ReturnsEveryPermission()
    {
        // Act
        var permissions = RolePermissions.For([Roles.Owner]);

        // Assert
        permissions.ShouldBe(
            [
                "workspace.admin.access",
                "workspace.settings.update",
                "workspace.blueprints.manage"
            ],
            ignoreOrder: true);
    }

    [TestCase("Member")]
    [TestCase("Auditor")]
    [TestCase("owner")]
    public void For_RoleWithoutPermissions_ReturnsNone(string role)
    {
        // Act
        var permissions = RolePermissions.For([role]);

        // Assert
        permissions.ShouldBeEmpty();
    }

    [Test]
    public void For_SeveralRoles_ReturnsEachPermissionOnce()
    {
        // Act
        var permissions = RolePermissions.For([Roles.Member, Roles.Owner, Roles.Owner]);

        // Assert
        permissions.ShouldBe(RolePermissions.For([Roles.Owner]), ignoreOrder: true);
    }
}