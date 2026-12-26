using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference.Behaviors;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.AddReference.Behaviors;

public class ValidateReferencedEntityBehaviorTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IEntityDefinitionGrain> _relatedGrainMock = null!;
    private ValidateReferencedEntityBehavior _sut = null!;
    private bool _nextCalled;

    [SetUp]
    public void Setup()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _relatedGrainMock = new Mock<IEntityDefinitionGrain>();
        _sut = new ValidateReferencedEntityBehavior(_grainFactoryMock.Object);
        _nextCalled = false;
    }

    [Test]
    public async Task Handle_WhenReferencedEntityExists_ShouldCallNext()
    {
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommand(relatedId, EntityReferenceType.OneToOne);

        SetupRelatedGrain(relatedId, CreateRelatedDto(relatedId));

        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _nextCalled.Should().BeTrue();
    }

    [Test]
    public async Task Handle_WhenReferencedEntityDoesNotExist_ShouldReturnValidationError()
    {
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommand(relatedId, EntityReferenceType.OneToMany);

        SetupRelatedGrain(relatedId, null);

        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Contain("does not exist");
        _nextCalled.Should().BeFalse();
    }

    private Task<Result<EntityDefinition>> NextAsync(CancellationToken _)
    {
        _nextCalled = true;
        return Task.FromResult(Result.Ok(new EntityDefinition(fields: null, references: null) { DisplayName = "Test" }));
    }

    private void SetupRelatedGrain(Guid relatedId, EntityDefinitionGrainDto? dto)
    {
        _grainFactoryMock
            .Setup(x => x.GetGrain<IEntityDefinitionGrain>(relatedId))
            .Returns(_relatedGrainMock.Object);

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
