using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.AddReference;

public class AddEntityReferenceHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityRelationshipGrain> _relationshipsMock = null!;
    private Mock<IEntityDefinitionGrain> _targetGrainMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private InheritanceRepositoryFixture _stored = null!;
    private AddEntityReferenceHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _relationshipsMock = new Mock<IEntityRelationshipGrain>();
        _targetGrainMock = new Mock<IEntityDefinitionGrain>();
        _mapperMock = new Mock<IMapper>();
        _stored = new InheritanceRepositoryFixture();

        _sut = new AddEntityReferenceHandler(
            _grains.Accessor, _mapperMock.Object, _stored.ReferenceChains);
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
        SetupAddReferenceResult(entityId, EntityDefinitionGrainResult.Success(updatedDto));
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
    public async Task Handle_WithTexts_ShouldPassThemAndTheRelatedNameToTheGrain()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();
        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(entityId, EntityDefinitionGrainResult.Success(CreateUpdatedDto(entityId, relatedId)));

        // Act
        await _sut.Handle(CreateNamedCommand(entityId, relatedId), CancellationToken.None);

        // Assert
        _relationshipsMock.Verify(x => x.AddAsync(entityId, It.Is<AddEntityReferenceGrainCommand>(sent =>
            sent.Name == "Buyer"
            && sent.Description == "Who pays"
            && sent.RequestedReverseSchemaName == "paidOrders"
            && sent.ReverseName == "Paid orders"
            && sent.ReverseDescription == "Orders to pay"
            && sent.RelatedEntityDisplayName == "Customer")));
    }

    private static AddEntityReferenceCommand CreateNamedCommand(Guid entityId, Guid relatedId) =>
        CreateCommand(entityId, relatedId) with
        {
            Name = "Buyer",
            Description = "Who pays",
            ReverseSchemaName = "paidOrders",
            ReverseName = "Paid orders",
            ReverseDescription = "Orders to pay"
        };

    [Test]
    public async Task Handle_WhenTheChainCannotBeRead_ShouldFailWithoutSaving()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();
        SetupExistingTarget(entityId, relatedId);
        _stored.FailReadOf(entityId);

        // Act
        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        _relationshipsMock.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(entityId, EntityDefinitionGrainResult.NotFound("Entity definition not found."));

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
        SetupAddReferenceResult(entityId, EntityDefinitionGrainResult.Validation("Reference limit exceeded."));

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
        SetupAddReferenceResult(entityId, new EntityDefinitionGrainResult { IsSuccess = true });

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

        SetupGrains(relatedId);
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
        SetupGrains(relatedId);
        _targetGrainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync(CreateTargetDto(relatedId));
    }

    private void SetupGrains(Guid relatedId)
    {
        _grains.SetupRelationships(_relationshipsMock.Object);
        _grains.SetupGrain(relatedId, _targetGrainMock.Object);
    }

    private void SetupAddReferenceResult(Guid entityId, EntityDefinitionGrainResult result)
    {
        _relationshipsMock
            .Setup(x => x.AddAsync(entityId, It.IsAny<AddEntityReferenceGrainCommand>()))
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