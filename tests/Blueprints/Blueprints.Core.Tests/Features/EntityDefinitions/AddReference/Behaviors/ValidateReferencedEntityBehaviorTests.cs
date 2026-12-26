using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference.Behaviors;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.AddReference.Behaviors;

public class ValidateReferencedEntityBehaviorTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _relatedGrainMock = null!;
    private ValidateReferencedEntityBehavior _sut = null!;
    private bool _nextCalled;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _relatedGrainMock = new Mock<IEntityDefinitionGrain>();
        _sut = new ValidateReferencedEntityBehavior(_grains.Accessor);
        _nextCalled = false;
    }

    [Test]
    public async Task Handle_WhenReferencedEntityExists_ShouldCallNext()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommand(relatedId, EntityReferenceType.OneToOne);

        SetupRelatedGrain(relatedId, CreateRelatedDto(relatedId));

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenReferencedEntityDoesNotExist_ShouldReturnNotFoundError()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommand(relatedId, EntityReferenceType.OneToMany);

        SetupRelatedGrain(relatedId, null);

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<NotFoundError>();
        _nextCalled.ShouldBeFalse();
    }

    private Task<Result<EntityDefinition>> NextAsync(CancellationToken _)
    {
        _nextCalled = true;
        return Task.FromResult(Result.Ok(new EntityDefinition(fields: null, references: null) { DisplayName = "Test" }));
    }

    private void SetupRelatedGrain(Guid relatedId, EntityDefinitionGrainDto? dto)
    {
        _grains.SetupGrain(relatedId, _relatedGrainMock.Object);

        _relatedGrainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync(dto);
    }

    private static AddEntityReferenceCommand CreateCommand(Guid relatedId, EntityReferenceType referenceType)
    {
        return new AddEntityReferenceCommand
        {
            EntityDefinitionId = Guid.CreateVersion7(),
            ReferenceType = referenceType,
            RelatedEntityDefinitionId = relatedId
        };
    }

    private static EntityDefinitionGrainDto CreateRelatedDto(Guid relatedId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = relatedId,
            SchemaName = "customer",
            DisplayName = "Customer"
        };
    }
}