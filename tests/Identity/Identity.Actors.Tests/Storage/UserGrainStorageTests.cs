using AutoMapper;
using Dilcore.Identity.Actors.Storage;
using Dilcore.Identity.Core.Abstractions;
using Dilcore.Identity.Domain;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Dilcore.Identity.Actors.Tests.Storage;

[TestFixture]
public class UserGrainStorageTests
{
    private Mock<IServiceScopeFactory> _scopeFactoryMock = null!;
    private Mock<IServiceScope> _scopeMock = null!;
    private Mock<IServiceProvider> _serviceProviderMock = null!;
    private Mock<IUserRepository> _userRepositoryMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private Mock<ILogger<UserGrainStorage>> _loggerMock = null!;
    private UserGrainStorage _storage = null!;
    private Mock<IGrainState<object>> _grainStateMock = null!;
    private const string IdentityId = "test-identity-id";
    private readonly GrainId _grainId = GrainId.Create("user", IdentityId);

    [SetUp]
    public void SetUp()
    {
        _scopeFactoryMock = new Mock<IServiceScopeFactory>();
        _scopeMock = new Mock<IServiceScope>();
        _serviceProviderMock = new Mock<IServiceProvider>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _mapperMock = new Mock<IMapper>();
        _loggerMock = new Mock<ILogger<UserGrainStorage>>();
        _grainStateMock = new Mock<IGrainState<object>>();

        // Setup Scope Factory Chain
        _scopeFactoryMock.Setup(x => x.CreateScope()).Returns(_scopeMock.Object);
        _scopeMock.Setup(x => x.ServiceProvider).Returns(_serviceProviderMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IUserRepository))).Returns(_userRepositoryMock.Object);

        _storage = new UserGrainStorage(_scopeFactoryMock.Object, _mapperMock.Object, _loggerMock.Object);
    }

    [Test]
    public async Task ReadStateAsync_ShouldLoadState_WhenUserExists()
    {
        // Arrange
        var user = User.Create(IdentityId, "test@example.com", "First", "Last", TimeProvider.System);
        SetupExistingUser(user);
        var userState = new UserState();
        _mapperMock.Setup(x => x.Map<object>(user)).Returns(userState);

        // Act
        await _storage.ReadStateAsync("UserStore", _grainId, _grainStateMock.Object);

        // Assert
        AssertLoadedState(userState, user.ETag.ToString());
    }

    [Test]
    public async Task ReadStateAsync_ShouldSetDefaultState_WhenUserNotFound()
    {
        // Arrange
        var result = Result.Ok<User?>(null);

        _userRepositoryMock.Setup(x => x.GetByIdentityIdAsync(IdentityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        await _storage.ReadStateAsync("UserStore", _grainId, _grainStateMock.Object);

        // Assert
        _grainStateMock.VerifySet(SetStateAny); // Should be new instance
        _grainStateMock.VerifySet(SetRecordExistsFalse);
        _grainStateMock.VerifySet(SetETagNull);
        _scopeFactoryMock.Verify(x => x.CreateScope(), Times.Once);
    }

    [Test]
    public async Task WriteStateAsync_ShouldStoreUser_WhenStateIsValid()
    {
        // Arrange
        var userState = CreateUserState();
        _grainStateMock.SetupGet(x => x.State).Returns(userState);
        var user = User.Create(IdentityId, "test@example.com", "First", "Last", TimeProvider.System);
        _mapperMock.Setup(x => x.Map<User>(userState)).Returns(user);
        SetupStoreSuccess(user, 12345);

        // Act
        await _storage.WriteStateAsync("UserStore", _grainId, _grainStateMock.Object);

        // Assert
        AssertStoredState(user);
    }

    [Test]
    public async Task ClearStateAsync_ShouldDeleteUser_WhenCalled()
    {
        // Arrange
        var userState = new UserState { Id = Guid.CreateVersion7(), IdentityId = IdentityId };
        _grainStateMock.SetupGet(x => x.State).Returns(userState);
        _grainStateMock.SetupGet(x => x.ETag).Returns("123");

        _userRepositoryMock.Setup(x => x.DeleteByIdentityIdAsync(IdentityId, 123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(true));

        // Act
        await _storage.ClearStateAsync("UserStore", _grainId, _grainStateMock.Object);

        // Assert
        _userRepositoryMock.Verify(x => x.DeleteByIdentityIdAsync(IdentityId, 123, It.IsAny<CancellationToken>()), Times.Once);
        _grainStateMock.VerifySet(SetRecordExistsFalse);
        _grainStateMock.VerifySet(SetETagNull);
        _scopeFactoryMock.Verify(x => x.CreateScope(), Times.Once);
    }

    [Test]
    public async Task ReadStateAsync_ShouldThrow_WhenRepositoryFails()
    {
        // Arrange
        _userRepositoryMock.Setup(x => x.GetByIdentityIdAsync(IdentityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail("DB error"));

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(ReadGrainStateAsync);

        // Verify scope was created before failure
        await Task.Delay(10); // Allow async to execute
        _scopeFactoryMock.Verify(x => x.CreateScope(), Times.Once);
    }

    [Test]
    public async Task WriteStateAsync_ShouldThrow_WhenRepositoryFails()
    {
        // Arrange
        var userState = new UserState { IdentityId = IdentityId };
        _grainStateMock.SetupGet(x => x.State).Returns(userState);
        _mapperMock.Setup(x => x.Map<User>(userState)).Returns(User.Create(IdentityId, "a@b.com", "F", "L", TimeProvider.System));

        _userRepositoryMock.Setup(x => x.StoreAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail("DB error"));

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(WriteGrainStateAsync);

        // Verify scope was created and RecordExists/ETag not set on failure
        await Task.Delay(10); // Allow async to execute
        _scopeFactoryMock.Verify(x => x.CreateScope(), Times.Once);
        _grainStateMock.VerifySet(SetRecordExistsTrue, Times.Never);
        _grainStateMock.VerifySet(SetETagAny, Times.Never);
    }

    [Test]
    public async Task ClearStateAsync_ShouldNotResetState_WhenEtagMismatch()
    {
        // Arrange
        var userState = new UserState { IdentityId = IdentityId };
        _grainStateMock.SetupGet(x => x.State).Returns(userState);
        _grainStateMock.SetupGet(x => x.ETag).Returns("123");

        _userRepositoryMock.Setup(x => x.DeleteByIdentityIdAsync(IdentityId, 123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(false)); // ETag mismatch

        // Act
        await _storage.ClearStateAsync("UserStore", _grainId, _grainStateMock.Object);

        // Assert
        _grainStateMock.VerifySet(SetStateAny, Times.Never);
        _grainStateMock.VerifySet(SetRecordExistsFalse, Times.Never);
        _grainStateMock.VerifySet(SetETagNull, Times.Never);
        _scopeFactoryMock.Verify(x => x.CreateScope(), Times.Once);
        _userRepositoryMock.Verify(x => x.DeleteByIdentityIdAsync(IdentityId, 123, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task WriteStateAsync_ShouldThrow_WhenStateIsInvalidType()
    {
        // Arrange
        _grainStateMock.SetupGet(x => x.State).Returns(new object()); // Invalid type

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(WriteGrainStateAsync);
    }

    [Test]
    public async Task ClearStateAsync_ShouldThrow_WhenStateIsInvalidType()
    {
        // Arrange
        _grainStateMock.SetupGet(x => x.State).Returns(new object()); // Invalid type

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(ClearGrainStateAsync);
    }

    [Test]
    public async Task ClearStateAsync_ShouldThrow_WhenRepositoryFails()
    {
        // Arrange
        var userState = new UserState { IdentityId = IdentityId };
        _grainStateMock.SetupGet(x => x.State).Returns(userState);
        _grainStateMock.SetupGet(x => x.ETag).Returns("123");

        _userRepositoryMock.Setup(x => x.DeleteByIdentityIdAsync(IdentityId, 123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail("DB error"));

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(ClearGrainStateAsync);
    }

    private void SetupExistingUser(User user)
    {
        _userRepositoryMock.Setup(x => x.GetByIdentityIdAsync(IdentityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<User?>(user));
    }

    private void AssertLoadedState(UserState userState, string eTag)
    {
        void SetLoadedUserState(IGrainState<object> state)
        {
            state.State = userState;
        }

        void SetLoadedETag(IGrainState<object> state)
        {
            state.ETag = eTag;
        }

        _grainStateMock.VerifySet(SetLoadedUserState);
        _grainStateMock.VerifySet(SetRecordExistsTrue);
        _grainStateMock.VerifySet(SetLoadedETag);
        _scopeFactoryMock.Verify(x => x.CreateScope(), Times.Once);
    }

    private static UserState CreateUserState()
    {
        return new UserState
        {
            Id = Guid.CreateVersion7(),
            IdentityId = IdentityId,
            Email = "test@example.com"
        };
    }

    private void SetupStoreSuccess(User user, long eTag)
    {
        _userRepositoryMock.Setup(x => x.StoreAsync(user, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(user with { ETag = eTag }));
    }

    private void AssertStoredState(User user)
    {
        _userRepositoryMock.Verify(x => x.StoreAsync(user, It.IsAny<CancellationToken>()), Times.Once);
        _grainStateMock.VerifySet(SetRecordExistsTrue);
        _grainStateMock.VerifySet(SetStoredETag);
        _scopeFactoryMock.Verify(x => x.CreateScope(), Times.Once);
    }

    private Task ReadGrainStateAsync()
    {
        return _storage.ReadStateAsync("UserStore", _grainId, _grainStateMock.Object);
    }

    private Task WriteGrainStateAsync()
    {
        return _storage.WriteStateAsync("UserStore", _grainId, _grainStateMock.Object);
    }

    private Task ClearGrainStateAsync()
    {
        return _storage.ClearStateAsync("UserStore", _grainId, _grainStateMock.Object);
    }

    private static void SetStateAny(IGrainState<object> state)
    {
        state.State = It.IsAny<object>();
    }

    private static void SetRecordExistsFalse(IGrainState<object> state)
    {
        state.RecordExists = false;
    }

    private static void SetRecordExistsTrue(IGrainState<object> state)
    {
        state.RecordExists = true;
    }

    private static void SetETagNull(IGrainState<object> state)
    {
        state.ETag = null;
    }

    private static void SetETagAny(IGrainState<object> state)
    {
        state.ETag = It.IsAny<string>();
    }

    private static void SetStoredETag(IGrainState<object> state)
    {
        state.ETag = "12345";
    }
}