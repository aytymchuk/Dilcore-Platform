using Dilcore.Identity.Store.Profiles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using DomainTenantAccess = Dilcore.Identity.Domain.TenantAccess;
using StoreTenantAccess = Dilcore.Identity.Store.Entities.TenantAccess;

namespace Dilcore.Identity.Store.Tests;

/// <summary>
/// Tests for UserMappingProfile AutoMapper configuration.
/// </summary>
[TestFixture]
public class UserMappingProfileTests
{
    private IMapper _mapper = null!;

    [SetUp]
    public void SetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);

        var configuration = new MapperConfiguration(AddUserMappingProfile, loggerFactory);

        _mapper = configuration.CreateMapper();
    }

    [Test]
    public void Configuration_ShouldBeValid()
    {
        // Arrange
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var configuration = new MapperConfiguration(AddUserMappingProfile, loggerFactory);

        // Act & Assert
        configuration.AssertConfigurationIsValid();
    }

    private static void AddUserMappingProfile(IMapperConfigurationExpression configuration)
    {
        configuration.AddProfile<UserMappingProfile>();
    }

    [Test]
    public void Map_UserToUserDocument_ShouldMapAllProperties()
    {
        // Arrange
        var user = CreateUserWithTenants("auth0|123456", "test@example.com", "John", "Doe", "tenant1", ["admin", "user"]);

        // Act
        var document = _mapper.Map<UserDocument>(user);

        // Assert
        AssertMappedDocument(document, user, "tenant1", ["admin", "user"]);
    }

    [Test]
    public void Map_UserDocumentToUser_ShouldMapAllProperties()
    {
        // Arrange
        var document = CreateUserDocument();

        // Act
        var user = _mapper.Map<User>(document);

        // Assert
        AssertMappedUser(user, document, "tenant2", ["viewer"]);
    }

    [Test]
    public void Map_RoundTrip_ShouldPreserveData()
    {
        // Arrange
        var originalUser = User.Create("auth0|roundtrip", "roundtrip@example.com", "Round", "Trip", TimeProvider.System);

        // Act
        var mappedUser = _mapper.Map<User>(_mapper.Map<UserDocument>(originalUser));

        // Assert
        AssertRoundTrip(mappedUser, originalUser);
    }

    private static User CreateUserWithTenants(
        string identityId,
        string email,
        string firstName,
        string lastName,
        string tenantId,
        string[] roles)
    {
        return User.Create(identityId, email, firstName, lastName, TimeProvider.System) with
        {
            Tenants = [new DomainTenantAccess { TenantId = tenantId, Roles = [.. roles] }]
        };
    }

    private static UserDocument CreateUserDocument()
    {
        return new UserDocument
        {
            Id = Guid.CreateVersion7(),
            ETag = 12345L,
            IdentityId = "auth0|123456",
            Email = "test@example.com",
            FirstName = "Jane",
            LastName = "Smith",
            CreatedAt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 16, 14, 45, 0, DateTimeKind.Utc),
            IsDeleted = false,
            Tenants = [new StoreTenantAccess { TenantId = "tenant2", Roles = ["viewer"] }]
        };
    }

    private static void AssertMappedDocument(UserDocument document, User user, string tenantId, string[] roles)
    {
        AssertDocumentIdentity(document, user);
        document.Tenants.ShouldNotBeNull();
        document.Tenants.Count.ShouldBe(1);
        document.Tenants[0].TenantId.ShouldBe(tenantId);
        document.Tenants[0].Roles.ShouldBe(roles, ignoreOrder: true);
    }

    private static void AssertDocumentIdentity(UserDocument document, User user)
    {
        document.Id.ShouldBe(user.Id);
        document.ETag.ShouldBe(user.ETag);
        document.IdentityId.ShouldBe(user.IdentityId);
        document.Email.ShouldBe(user.Email);
        document.FirstName.ShouldBe(user.FirstName);
        document.LastName.ShouldBe(user.LastName);
        document.CreatedAt.ShouldBe(user.CreatedAt);
        document.UpdatedAt.ShouldBe(user.UpdatedAt);
    }

    private static void AssertMappedUser(User user, UserDocument document, string tenantId, string[] roles)
    {
        AssertUserIdentity(user, document);
        user.Tenants.ShouldNotBeNull();
        user.Tenants.Count.ShouldBe(1);
        user.Tenants[0].TenantId.ShouldBe(tenantId);
        user.Tenants[0].Roles.ShouldBe(roles);
    }

    private static void AssertUserIdentity(User user, UserDocument document)
    {
        user.Id.ShouldBe(document.Id);
        user.ETag.ShouldBe(document.ETag);
        user.IdentityId.ShouldBe(document.IdentityId);
        user.Email.ShouldBe(document.Email);
        user.FirstName.ShouldBe(document.FirstName);
        user.LastName.ShouldBe(document.LastName);
        user.CreatedAt.ShouldBe(document.CreatedAt);
        user.UpdatedAt.ShouldBe(document.UpdatedAt);
    }

    private static void AssertRoundTrip(User mappedUser, User originalUser)
    {
        mappedUser.Id.ShouldBe(originalUser.Id);
        mappedUser.ETag.ShouldBe(originalUser.ETag);
        mappedUser.IdentityId.ShouldBe(originalUser.IdentityId);
        mappedUser.Email.ShouldBe(originalUser.Email);
        mappedUser.FirstName.ShouldBe(originalUser.FirstName);
        mappedUser.LastName.ShouldBe(originalUser.LastName);
        mappedUser.CreatedAt.ShouldBe(originalUser.CreatedAt);
        mappedUser.UpdatedAt.ShouldBe(originalUser.UpdatedAt);
    }
}