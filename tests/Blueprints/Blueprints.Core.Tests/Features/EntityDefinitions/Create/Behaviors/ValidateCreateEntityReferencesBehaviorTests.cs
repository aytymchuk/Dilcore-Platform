using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Create.Behaviors;

public class ValidateCreateEntityReferencesBehaviorTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IEntityDefinitionGrain> _targetGrainMock = null!;
    private ValidateCreateEntityReferencesBehavior _sut = null!;
    private bool _nextCalled;

    [SetUp]
    public void Setup()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _targetGrainMock = new Mock<IEntityDefinitionGrain>();
        _sut = new ValidateCreateEntityReferencesBehavior(_grainFactoryMock.Object);
        _nextCalled = false;
    }

    [Test]
    public async Task Handle_WhenReferencesIsNull_ShouldCallNextWithoutCallingGrain()
    {
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            References = null!,
            Fields = []
        };

        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _nextCalled.Should().BeTrue();
        _grainFactoryMock.Verify(x => x.GetGrain<IEntityDefinitionGrain>(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenReferencesIsEmpty_ShouldCallNextWithoutCallingGrain()
    {
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            References = [],
            Fields = []
        };

        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _nextCalled.Should().BeTrue();
        _grainFactoryMock.Verify(x => x.GetGrain<IEntityDefinitionGrain>(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenAllReferencedEntitiesExist_ShouldCallNext()
    {
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommandWithReferences(CreateReference(relatedId, EntityReferenceType.OneToOne));

        SetupGrain(relatedId, _targetGrainMock, CreateDto(relatedId, "customer", "Customer"));

        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _nextCalled.Should().BeTrue();
    }

    [Test]
    public async Task Handle_WhenReferencedEntityDoesNotExist_ShouldReturnValidationError()
    {
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommandWithReferences(CreateReference(relatedId, EntityReferenceType.OneToMany));

        SetupGrain(relatedId, _targetGrainMock, null);

        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Contain("does not exist");
        _nextCalled.Should().BeFalse();
    }

    [Test]
    public async Task Handle_WhenMultipleReferencesAndOneDoesNotExist_ShouldReturnValidationError()
    {
        var existingId = Guid.CreateVersion7();
        var missingId = Guid.CreateVersion7();
        var command = CreateCommandWithReferences(
            CreateReference(existingId, EntityReferenceType.OneToOne),
            CreateReference(missingId, EntityReferenceType.ManyToOne));

        SetupGrain(existingId, new Mock<IEntityDefinitionGrain>(), CreateDto(existingId, "existing", "Existing"));
        SetupGrain(missingId, _targetGrainMock, null);

        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Contain(missingId.ToString());
        _nextCalled.Should().BeFalse();
    }

    private Task<Result<EntityDefinition>> NextAsync(CancellationToken _)
    {
        _nextCalled = true;
        return Task.FromResult(Result.Ok(new EntityDefinition(fields: null) { DisplayName = "Test" }));
    }

    private void SetupGrain(Guid relatedId, Mock<IEntityDefinitionGrain> grainMock, EntityDefinitionGrainDto? dto)
    {
        _grainFactoryMock
            .Setup(x => x.GetGrain<IEntityDefinitionGrain>(relatedId))
            .Returns(grainMock.Object);

        grainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync(dto);
    }

    private static EntityReferenceParameters CreateReference(Guid relatedId, EntityReferenceType referenceType)
    {
        return new EntityReferenceParameters
        {
            RelatedEntityDefinitionId = relatedId,
            ReferenceType = referenceType
        };
    }

    private static CreateEntityDefinitionCommand CreateCommandWithReferences(params EntityReferenceParameters[] references)
    {
        return new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            References = [.. references],
            Fields = []
        };
    }

    private static EntityDefinitionGrainDto CreateDto(Guid id, string schemaName, string displayName)
    {
        return new EntityDefinitionGrainDto
        {
            Id = id,
            SchemaName = schemaName,
            DisplayName = displayName
        };
    }
}
