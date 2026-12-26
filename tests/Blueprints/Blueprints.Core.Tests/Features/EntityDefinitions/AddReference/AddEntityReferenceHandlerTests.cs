using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.AddReference;

public class AddEntityReferenceHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IEntityDefinitionGrain> _sourceGrainMock = null!;
    private Mock<IEntityDefinitionGrain> _targetGrainMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private AddEntityReferenceHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _sourceGrainMock = new Mock<IEntityDefinitionGrain>();
        _targetGrainMock = new Mock<IEntityDefinitionGrain>();
        _mapperMock = new Mock<IMapper>();

        _sut = new AddEntityReferenceHandler(_grainFactoryMock.Object, _mapperMock.Object);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnMappedEntity()
    {
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();
        var updatedDto = CreateUpdatedDto(entityId, relatedId);
        var expectedEntity = new EntityDefinition(fields: null) { Id = entityId, SchemaName = "order", DisplayName = "Order" };

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(EntityDefinitionGrainResult.Success(updatedDto));
        _mapperMock
            .Setup(x => x.Map<EntityDefinition>(updatedDto))
            .Returns(expectedEntity);

        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(expectedEntity);
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(EntityDefinitionGrainResult.NotFound("Entity definition not found."));

        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        AssertFailedWith<NotFoundError>(result, "not found");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidationError_ShouldMapToValidationError()
    {
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(EntityDefinitionGrainResult.Validation("Reference limit exceeded."));

        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Should().BeOfType<ValidationError>()
            .Which.Message.Should().Be("Reference limit exceeded.");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsSuccessWithoutEntity_ShouldReturnUnexpectedError()
    {
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupExistingTarget(entityId, relatedId);
        SetupAddReferenceResult(new EntityDefinitionGrainResult { IsSuccess = true });

        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

        AssertFailedWith<UnexpectedError>(result, "without entity");
    }

    [Test]
    public async Task Handle_WhenTargetIsDeletedConcurrently_ShouldReturnNotFoundError()
    {
        var entityId = Guid.CreateVersion7();
        var relatedId = Guid.CreateVersion7();

        SetupGrains(entityId, relatedId);
        _targetGrainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync((EntityDefinitionGrainDto?)null);

        var result = await _sut.Handle(CreateCommand(entityId, relatedId), CancellationToken.None);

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
        _grainFactoryMock
            .Setup(x => x.GetGrain<IEntityDefinitionGrain>(entityId))
            .Returns(_sourceGrainMock.Object);
        _grainFactoryMock
            .Setup(x => x.GetGrain<IEntityDefinitionGrain>(relatedId))
            .Returns(_targetGrainMock.Object);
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
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Should().BeOfType<TError>()
            .Which.Message.Should().Contain(messageFragment);
    }
}
