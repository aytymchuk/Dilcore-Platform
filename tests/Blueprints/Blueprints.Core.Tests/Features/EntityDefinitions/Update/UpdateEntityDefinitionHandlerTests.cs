using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Update;

public class UpdateEntityDefinitionHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _grainMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private UpdateEntityDefinitionHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _grainMock = new Mock<IEntityDefinitionGrain>();
        _mapperMock = new Mock<IMapper>();

        _sut = new UpdateEntityDefinitionHandler(_grains.Accessor, _mapperMock.Object);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnMappedEntity()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var dto = CreateGrainDto(entityId);
        var expectedEntity = new EntityDefinition(fields: null) { Id = entityId, SchemaName = "myEntity", DisplayName = "My Entity" };

        SetupGrain(entityId);
        SetupUpdateResult(EntityDefinitionGrainResult.Success(dto));
        SetupUpdateMapping(dto, expectedEntity);

        // Act
        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(expectedEntity);
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupFailedUpdate(entityId, EntityDefinitionGrainResult.NotFound("Entity definition does not exist."));

        // Act
        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        // Assert
        AssertFailedWith<NotFoundError>(result, "does not exist");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsETagMismatch_ShouldMapToConflictError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupFailedUpdate(entityId, EntityDefinitionGrainResult.ETagMismatch("ETag mismatch."));

        // Act
        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        // Assert
        AssertFailedWith<ConflictError>(result, "ETag");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidationError_ShouldMapToValidationError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupFailedUpdate(entityId, EntityDefinitionGrainResult.Validation("Invalid field type."));

        // Act
        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Message.ShouldBe("Invalid field type.");
    }

    [Test]
    public async Task Handle_WhenGrainNamesTheRejectedField_ShouldKeepItsPath()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        SetupFailedUpdate(entityId, EntityDefinitionGrainResult.Validation("Taken.", "fields[1]"));

        // Act
        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Path.ShouldBe("fields[1]");
    }

    private void SetupFailedUpdate(Guid entityId, EntityDefinitionGrainResult result)
    {
        SetupGrain(entityId);
        SetupUpdateResult(result);
        SetupCommandMapping();
    }

    private void SetupGrain(Guid entityId)
    {
        _grains.SetupGrain(entityId, _grainMock.Object);
    }

    private void SetupUpdateResult(EntityDefinitionGrainResult result)
    {
        _grainMock
            .Setup(x => x.UpdateAsync(It.IsAny<UpdateEntityDefinitionGrainCommand>()))
            .ReturnsAsync(result);
    }

    private void SetupUpdateMapping(EntityDefinitionGrainDto dto, EntityDefinition expectedEntity)
    {
        SetupCommandMapping();
        _mapperMock
            .Setup(x => x.Map<EntityDefinition>(dto))
            .Returns(expectedEntity);
    }

    private void SetupCommandMapping()
    {
        _mapperMock
            .Setup(x => x.Map<UpdateEntityDefinitionGrainCommand>(It.IsAny<UpdateEntityDefinitionCommand>()))
            .Returns(new UpdateEntityDefinitionGrainCommand { ETag = 1, Fields = [] });
    }

    private static UpdateEntityDefinitionCommand CreateCommand(Guid entityId)
    {
        return new UpdateEntityDefinitionCommand { Id = entityId, ETag = 1, Fields = [] };
    }

    private static EntityDefinitionGrainDto CreateGrainDto(Guid entityId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = entityId,
            SchemaName = "myEntity",
            DisplayName = "My Entity",
            ETag = 2,
            Fields = [],
            References = [],
            Tags = []
        };
    }

    private static void AssertFailedWith<TError>(ResultBase result, string messageFragment)
        where TError : IError
    {
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<TError>().Message.ShouldContain(messageFragment);
    }
}