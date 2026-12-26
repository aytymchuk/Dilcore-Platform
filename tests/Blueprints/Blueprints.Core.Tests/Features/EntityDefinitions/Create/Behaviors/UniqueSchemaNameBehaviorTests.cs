using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Create.Behaviors;

public class UniqueSchemaNameBehaviorTests
{
    private Mock<IEntityDefinitionRepository> _repositoryMock = null!;
    private UniqueSchemaNameBehavior _sut = null!;
    private bool _nextCalled;

    [SetUp]
    public void Setup()
    {
        _repositoryMock = new Mock<IEntityDefinitionRepository>();
        _sut = new UniqueSchemaNameBehavior(_repositoryMock.Object);
        _nextCalled = false;
    }

    [Test]
    public async Task Handle_WhenDisplayNameHasNoAlphanumeric_ShouldReturnValidationErrorWithoutCallingRepository()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "!!!",
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("alphanumeric");
        _repositoryMock.Verify(x => x.ExistsBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenSchemaNameDoesNotExist_ShouldCallNextAndInvokeRepositoryWithGeneratedSchemaName()
    {
        // Arrange
        var command = CreateNamedCommand();
        SetupSchemaNameExists(false);

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        AssertGeneratedSchemaLookup(result);
    }

    [Test]
    public async Task Handle_WhenSchemaNameAlreadyExists_ShouldReturnConflictErrorWithoutCallingNext()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            Fields = []
        };
        _repositoryMock
            .Setup(x => x.ExistsBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(true));

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("already exists");
        _nextCalled.ShouldBeFalse();
    }

    [Test]
    public async Task Handle_WhenRepositoryThrows_ShouldPropagateException()
    {
        // Arrange
        var expectedMessage = "Database connection failed";
        SetupRepositoryThrow(expectedMessage);

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(HandleNamedCommandAsync);

        // Assert
        exception.Message.ShouldContain(expectedMessage);
        _nextCalled.ShouldBeFalse();
    }

    [Test]
    public async Task Handle_WhenSchemaNameIsReserved_ShouldReturnValidationErrorWithoutCallingRepository()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            SchemaName = "id",
            DisplayName = "My Entity",
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("is not valid");
        _repositoryMock.Verify(x => x.ExistsBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenDisplayNameProducesReservedSchemaName_ShouldReturnValidationErrorWithoutCallingRepository()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "Type",
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("is not valid");
        _repositoryMock.Verify(x => x.ExistsBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenDisplayNameProducesInvalidFormatSchemaName_ShouldReturnValidationErrorWithoutCallingRepository()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "123 Entity",
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("is not valid");
        _repositoryMock.Verify(x => x.ExistsBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private Task<Result<EntityDefinition>> NextAsync(CancellationToken _)
    {
        _nextCalled = true;
        return Task.FromResult(Result.Ok(new EntityDefinition { DisplayName = "Test" }));
    }

    private static CreateEntityDefinitionCommand CreateNamedCommand()
    {
        return new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            Fields = []
        };
    }

    private void SetupSchemaNameExists(bool exists)
    {
        _repositoryMock
            .Setup(x => x.ExistsBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(exists));
    }

    private void SetupRepositoryThrow(string message)
    {
        _repositoryMock
            .Setup(x => x.ExistsBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(message));
    }

    private Task<Result<EntityDefinition>> HandleNamedCommandAsync()
    {
        return _sut.Handle(CreateNamedCommand(), NextAsync, CancellationToken.None);
    }

    private void AssertGeneratedSchemaLookup(Result<EntityDefinition> result)
    {
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
        _repositoryMock.Verify(
            x => x.ExistsBySchemaNameAsync("myEntity", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}