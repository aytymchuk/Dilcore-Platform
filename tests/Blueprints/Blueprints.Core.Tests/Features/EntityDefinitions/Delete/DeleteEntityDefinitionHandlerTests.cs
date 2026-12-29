using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Delete;

public class DeleteEntityDefinitionHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _grainMock = null!;
    private DeleteEntityDefinitionHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _grainMock = new Mock<IEntityDefinitionGrain>();

        _sut = new DeleteEntityDefinitionHandler(_grains.Accessor);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnSuccess()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var dto = CreateGrainDto(entityId);

        SetupGrain(entityId);

        _grainMock
            .Setup(x => x.DeleteAsync())
            .ReturnsAsync(EntityDefinitionGrainResult.Success(dto));

        // Act
        var result = await _sut.Handle(new DeleteEntityDefinitionCommand(entityId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);

        _grainMock
            .Setup(x => x.DeleteAsync())
            .ReturnsAsync(EntityDefinitionGrainResult.NotFound("Entity definition does not exist."));

        // Act
        var result = await _sut.Handle(new DeleteEntityDefinitionCommand(entityId), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<NotFoundError>().Message.ShouldContain("does not exist");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidation_ShouldMapToValidationError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);

        _grainMock
            .Setup(x => x.DeleteAsync())
            .ReturnsAsync(EntityDefinitionGrainResult.Validation("Cannot delete while references exist."));

        // Act
        var result = await _sut.Handle(new DeleteEntityDefinitionCommand(entityId), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Message.ShouldContain("references exist");
    }

    private void SetupGrain(Guid entityId)
    {
        _grains.SetupGrain(entityId, _grainMock.Object);
    }

    private static EntityDefinitionGrainDto CreateGrainDto(Guid entityId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = entityId,
            SchemaName = "myEntity",
            DisplayName = "My Entity",
            ETag = 1,
            Fields = [],
            References = [],
            Tags = []
        };
    }
}