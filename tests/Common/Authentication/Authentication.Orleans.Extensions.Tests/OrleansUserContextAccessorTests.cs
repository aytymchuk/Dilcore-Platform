using Shouldly;

namespace Dilcore.Authentication.Orleans.Extensions.Tests;

[TestFixture]
public class OrleansUserContextAccessorTests
{
    [TearDown]
    public void TearDown()
    {
        OrleansUserContextAccessor.SetUserContext(null);
    }

    [Test]
    public void SetUserContext_ShouldStoreContextInRequestContext()
    {
        // Act
        var userContext = new UserContext("id", "email", "name", ["t1", "t2"], ["r1", "r2"], ["p1", "p2"]);
        OrleansUserContextAccessor.SetUserContext(userContext);
        var result = OrleansUserContextAccessor.GetUserContext();

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe("id");
        result.Email.ShouldBe("email");
        result.FullName.ShouldBe("name");
        result.Tenants.ShouldBe(["t1", "t2"]);
        result.Roles.ShouldBe(["r1", "r2"]);
        result.Permissions.ShouldBe(["p1", "p2"]);
    }

    [Test]
    public void SetUserContext_ShouldClearContext_WhenNullPassed()
    {
        // Act
        var userContext = new UserContext("id", "email", "name", ["tenant1"], ["role1"], []);
        OrleansUserContextAccessor.SetUserContext(userContext);
        OrleansUserContextAccessor.SetUserContext(null);
        var result = OrleansUserContextAccessor.GetUserContext();

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void GetUserContext_ShouldReturnNull_WhenNoContextSet()
    {
        // Act
        var result = OrleansUserContextAccessor.GetUserContext();

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void SetUserContext_ShouldOverwriteExistingContext()
    {
        // Act
        var context1 = new UserContext("user1", "user1@test.com", "User One", ["t1"], ["r1"], []);
        var context2 = new UserContext("user2", "user2@test.com", "User Two", ["t2"], ["r2"], []);
        OrleansUserContextAccessor.SetUserContext(context1);
        var firstResult = OrleansUserContextAccessor.GetUserContext();
        OrleansUserContextAccessor.SetUserContext(context2);
        var secondResult = OrleansUserContextAccessor.GetUserContext();

        // Assert
        AssertStoredContext(firstResult, "user1", "t1", "r1");
        AssertStoredContext(secondResult, "user2", "t2", "r2");
    }

    private static void AssertStoredContext(IUserContext? result, string id, string tenant, string role)
    {
        result.ShouldNotBeNull();
        result.Id.ShouldBe(id);
        result.Tenants.ShouldBe([tenant]);
        result.Roles.ShouldBe([role]);
    }
}