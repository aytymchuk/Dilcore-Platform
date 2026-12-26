using Moq;
using Shouldly;

namespace Dilcore.Identity.Domain.Tests;

public class UserTests
{
    [Test]
    public void Create_ShouldInitializeUser_WithCorrectValues()
    {
        // Arrange
        var identityId = "auth0|123456";
        var email = "test@example.com";
        var firstName = "John";
        var lastName = "Doe";
        var now = DateTimeOffset.UtcNow;
        var timeProvider = CreateTimeProvider(now);

        // Act
        var user = User.Create(identityId, email, firstName, lastName, timeProvider);

        // Assert
        AssertCreatedUser(user, identityId, email, firstName, lastName, now);
    }

    private static TimeProvider CreateTimeProvider(DateTimeOffset now)
    {
        var timeProviderMock = new Mock<TimeProvider>();
        timeProviderMock.Setup(x => x.GetUtcNow()).Returns(now);
        return timeProviderMock.Object;
    }

    private static void AssertCreatedUser(
        User user,
        string identityId,
        string email,
        string firstName,
        string lastName,
        DateTimeOffset now)
    {
        user.ShouldNotBeNull();
        user.Id.ShouldNotBe(Guid.Empty);
        user.IdentityId.ShouldBe(identityId);
        user.Email.ShouldBe(email);
        user.FirstName.ShouldBe(firstName);
        user.LastName.ShouldBe(lastName);
        user.FullName.ShouldBe("John Doe");
        user.CreatedAt.ShouldBe(now.UtcDateTime);
        user.UpdatedAt.ShouldBe(now.UtcDateTime);
        user.UpdatedAt.ShouldBe(user.CreatedAt);
        user.ETag.ShouldNotBe(0);
    }
}
