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
                "workspace.blueprints.manage",
                "workspace.data.read",
                "workspace.data.write"
            ],
            ignoreOrder: true);
    }

    [Test]
    public void For_Member_ReturnsDataReadAndWritePermissions()
    {
        // Act
        var permissions = RolePermissions.For([Roles.Member]);

        // Assert
        permissions.ShouldBe(
            [
                "workspace.data.read",
                "workspace.data.write"
            ],
            ignoreOrder: true);
    }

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