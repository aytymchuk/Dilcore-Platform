using AutoMapper;
using Dilcore.Identity.Actors.Profiles;
using Dilcore.Identity.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using DomainTenantAccess = Dilcore.Identity.Domain.TenantAccess;
using ActorsTenantAccess = Dilcore.Identity.Actors.Abstractions.TenantAccess;

namespace Dilcore.Identity.Actors.Tests;

/// <summary>
/// Tests for UserStateMappingProfile AutoMapper configuration.
/// </summary>
[TestFixture]
public class UserStateMappingProfileTests
{
    private IMapper _mapper = null!;

    [SetUp]
    public void SetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);

        var configuration = new MapperConfiguration(AddUserStateMappingProfile, loggerFactory);

        _mapper = configuration.CreateMapper();
    }

    [Test]
    public void Configuration_ShouldBeValid()
    {
        // Act
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var configuration = new MapperConfiguration(AddUserStateMappingProfile, loggerFactory);

        // Assert
        configuration.AssertConfigurationIsValid();
    }

    private static void AddUserStateMappingProfile(IMapperConfigurationExpression configuration)
    {
        configuration.AddProfile<UserStateMappingProfile>();
    }

    [Test]
    public void Map_UserToUserState_ShouldMapAllProperties()
    {
        // Arrange
        var user = CreateUser("auth0|user1", "user1@example.com", "Actor", "Tester", "tenant-actor", "editor");

        // Act
        var userState = _mapper.Map<UserState>(user);

        // Assert
        AssertMappedUserState(userState, user, "tenant-actor", "editor");
    }

    [Test]
    public void Map_UserStateToUser_ShouldMapAllProperties()
    {
        // Arrange
        var userState = CreateUserState();

        // Act
        var user = _mapper.Map<User>(userState);

        // Assert
        AssertMappedUser(user, userState, "tenant-state", "admin");
    }

    private static User CreateUser(
        string identityId,
        string email,
        string firstName,
        string lastName,
        string tenantId,
        string role)
    {
        return User.Create(identityId, email, firstName, lastName, TimeProvider.System) with
        {
            Tenants = [new DomainTenantAccess { TenantId = tenantId, Roles = [role] }]
        };
    }

    private static UserState CreateUserState()
    {
        return new UserState
        {
            Id = Guid.CreateVersion7(),
            ETag = 999L,
            IdentityId = "auth0|state1",
            Email = "state@example.com",
            FirstName = "State",
            LastName = "User",
            RegisteredAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow.AddHours(1),
            IsRegistered = true,
            Tenants = [new ActorsTenantAccess { TenantId = "tenant-state", Roles = ["admin"] }]
        };
    }

    private static void AssertMappedUserState(UserState userState, User user, string tenantId, string role)
    {
        AssertUserStateIdentity(userState, user);
        userState.IsRegistered.ShouldBeTrue();
        userState.Tenants.ShouldNotBeNull();
        userState.Tenants.Count.ShouldBe(1);
        userState.Tenants[0].TenantId.ShouldBe(tenantId);
        userState.Tenants[0].Roles.ShouldBe([role]);
    }

    private static void AssertUserStateIdentity(UserState userState, User user)
    {
        userState.Id.ShouldBe(user.Id);
        userState.ETag.ShouldBe(user.ETag);
        userState.IdentityId.ShouldBe(user.IdentityId);
        userState.Email.ShouldBe(user.Email);
        userState.FirstName.ShouldBe(user.FirstName);
        userState.LastName.ShouldBe(user.LastName);
        userState.RegisteredAt.ShouldBe(user.CreatedAt);
        userState.UpdatedAt.ShouldBe(user.UpdatedAt);
    }

    private static void AssertMappedUser(User user, UserState userState, string tenantId, string role)
    {
        AssertUserIdentity(user, userState);
        user.Tenants.ShouldNotBeNull();
        user.Tenants.Count.ShouldBe(1);
        user.Tenants[0].TenantId.ShouldBe(tenantId);
        user.Tenants[0].Roles.ShouldBe([role]);
    }

    private static void AssertUserIdentity(User user, UserState userState)
    {
        user.Id.ShouldBe(userState.Id);
        user.ETag.ShouldBe(userState.ETag);
        user.IdentityId.ShouldBe(userState.IdentityId);
        user.Email.ShouldBe(userState.Email);
        user.FirstName.ShouldBe(userState.FirstName);
        user.LastName.ShouldBe(userState.LastName);
        user.CreatedAt.ShouldBe(userState.RegisteredAt);
        user.UpdatedAt.ShouldBe(userState.UpdatedAt!.Value);
    }
}