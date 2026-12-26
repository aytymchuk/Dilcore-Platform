using Dilcore.Identity.Store.Repositories;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.Results.Abstractions;

namespace Dilcore.Identity.Store.Tests;

[TestFixture]
public class UserRepositoryTests
{
    private Mock<IGenericRepository<UserDocument>> _collection = null!;
    private Mock<IMapper> _mapper = null!;
    private UserRepository _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _collection = new Mock<IGenericRepository<UserDocument>>();
        _mapper = new Mock<IMapper>();
        _sut = new UserRepository(_collection.Object, _mapper.Object);
    }

    [Test]
    public async Task GetByIdentityIdAsync_WhenDocumentIsMissing_ReturnsNull()
    {
        // Act
        _collection
            .Setup(x => x.GetAsync(It.IsAny<FilterDefinition<UserDocument>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<UserDocument>(new DocumentNotFoundError()));

        var result = await _sut.GetByIdentityIdAsync("missing");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Test]
    public async Task StoreAsync_WhenDuplicateKey_ReturnsConflictError()
    {
        // Arrange
        var user = CreateUser();
        SetupMappedDocument(user);
        _collection
            .Setup(x => x.StoreAsync(It.IsAny<UserDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<UserDocument>(new DuplicateKeyError()));

        // Act
        var result = await _sut.StoreAsync(user);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
    }

    private static User CreateUser()
    {
        return new User
        {
            IdentityId = "identity",
            Email = "existing@example.com",
            FirstName = "Existing",
            LastName = "User"
        };
    }

    private void SetupMappedDocument(User user)
    {
        _mapper.Setup(x => x.Map<UserDocument>(user)).Returns(new UserDocument
        {
            IdentityId = user.IdentityId,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName
        });
    }

    [Test]
    public async Task DeleteByIdentityIdAsync_WhenDocumentIsMissing_ReturnsFalse()
    {
        // Arrange
        _collection
            .Setup(x => x.DeleteAsync(It.IsAny<FilterDefinition<UserDocument>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<bool>(new DocumentNotFoundError()));

        // Act
        var result = await _sut.DeleteByIdentityIdAsync("identity", 1);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeFalse();
    }
}