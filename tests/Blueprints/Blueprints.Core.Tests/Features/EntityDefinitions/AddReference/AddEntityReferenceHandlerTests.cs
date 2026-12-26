using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.AddReference;

public class AddEntityReferenceHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _sourceGrainMock = null!;
    private Mock<IEntityDefinitionGrain> _targetGrainMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private AddEntityReferenceHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _sourceGrainMock = new Mock<IEntityDefinitionGrain>();
        _targetGrainMock = new Mock<IEntityDefinitionGrain>();
        _mapperMock = new Mock<IMapper>();

        _sut = new AddEntityReferenceHandler(_grains.Accessor, _mapperMock.Object);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnMappedEntity()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();
        var updatedDto = CreateUpdatedDto(entityId, relatedId);
        var expectedEntity = new EntityDefinition(fields: null) { Id = entityId, SchemaName = "order", DisplayName = "Order" };
        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(EntityDefinitionGrainResult.Success(updatedDto));
        _mapperMock
            .Setup(x => x.Map<EntityDefinition>(updatedDto))
            .Returns(expectedEntity);

        // Act
        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(expectedEntity);
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(EntityDefinitionGrainResult.NotFound("Entity definition not found."));

        // Act
        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        // Assert
        AssertFailedWith<NotFoundError>(result, "not found");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidationError_ShouldMapToValidationError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(EntityDefinitionGrainResult.Validation("Reference limit exceeded."));

        // Act
        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Message.ShouldBe("Reference limit exceeded.");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsSuccessWithoutEntity_ShouldReturnUnexpectedError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(new EntityDefinitionGrainResult { IsSuccess = true });

        // Act
        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        // Assert
        AssertFailedWith<UnexpectedError>(result, "without entity");
    }

    [Test]
    public async Task Handle_WhenTargetIsDeletedConcurrently_ShouldReturnNotFoundError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupGrains(entityId, relatedId);
        _targetGrainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync((EntityDefinitionGrainDto?)null);

        // Act
        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        // Assert
        AssertFailedWith<NotFoundError>(result, "Referenced entity definition not found");
    }

    private void SetupExistingTarget(Guid entityId, Guid relatedId)
    {
        SetupGrains(entityId, relatedId);
        _targetGrainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync(CreateTargetDto(relatedId));
    }

    private void SetupGrains(Guid entityId, Guid relatedId)
    {
        _grains.SetupGrain(entityId, _sourceGrainMock.Object);
        _grains.SetupGrain(relatedId, _targetGrainMock.Object);
    }

    private void SetupAddReferenceResult(EntityDefinitionGrainResult result)
    {
        _sourceGrainMock
            .Setup(x => x.AddReferenceAsync(It.IsAny<AddEntityReferenceGrainCommand>()))
            .ReturnsAsync(result);
    }

    private static AddEntityReferenceCommand CreateCommand(Guid entityId, Guid relatedId)
    {
        return new AddEntityReferenceCommand
        {
            EntityDefinitionId = entityId,
            RelatedEntityDefinitionId = relatedId,
            ReferenceType = EntityReferenceType.OneToOne
        };
    }

    private static EntityDefinitionGrainDto CreateTargetDto(Guid relatedId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = relatedId,
            SchemaName = "customer",
            DisplayName = "Customer",
            ETag = 1,
            Fields = [],
            References = [],
            Tags = []
        };
    }

    private static EntityDefinitionGrainDto CreateUpdatedDto(Guid entityId, Guid relatedId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = entityId,
            SchemaName = "order",
            DisplayName = "Order",
            ETag = 2,
            Fields = [],
            References = [new EntityReferenceGrainDto { SchemaName = "customer", ReferenceType = "OneToOne", RelatedEntityDefinitionId = relatedId, RelatedEntitySchemaName = "customer" }],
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