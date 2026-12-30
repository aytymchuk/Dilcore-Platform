using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Create.Behaviors;

public class ValidateCreateEntityReferencesBehaviorTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _targetGrainMock = null!;
    private ValidateCreateEntityReferencesBehavior _sut = null!;
    private bool _nextCalled;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _targetGrainMock = new Mock<IEntityDefinitionGrain>();
        _sut = new ValidateCreateEntityReferencesBehavior(_grains.Accessor);
        _nextCalled = false;
    }

    [Test]
    public async Task Handle_WhenReferencesIsNull_ShouldCallNextWithoutCallingGrain()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            References = null!,
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
        _grains.VerifyNeverCalled();
    }

    [Test]
    public async Task Handle_WhenReferencesIsEmpty_ShouldCallNextWithoutCallingGrain()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            References = [],
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
        _grains.VerifyNeverCalled();
    }

    [Test]
    public async Task Handle_WhenAllReferencedEntitiesExist_ShouldCallNext()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommandWithReferences(CreateReference(relatedId, EntityReferenceType.OneToOne));

        SetupGrain(relatedId, _targetGrainMock, CreateDto(relatedId, "customer", "Customer"));

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenReferencedEntityDoesNotExist_ShouldReturnValidationError()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var command = CreateCommandWithReferences(CreateReference(relatedId, EntityReferenceType.OneToMany));

        SetupGrain(relatedId, _targetGrainMock, null);

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("does not exist");
        _nextCalled.ShouldBeFalse();
    }

    [Test]
    public async Task Handle_WhenMultipleReferencesAndOneDoesNotExist_ShouldReturnValidationError()
    {
        // Arrange
        var existingId = Guid.CreateVersion7();
        var missingId = Guid.CreateVersion7();
        var command = CreateCommandWithReferences(
            CreateReference(existingId, EntityReferenceType.OneToOne),
            CreateReference(missingId, EntityReferenceType.ManyToOne));

        SetupGrain(existingId, new Mock<IEntityDefinitionGrain>(), CreateDto(existingId, "existing", "Existing"));
        SetupGrain(missingId, _targetGrainMock, null);

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        AssertMissing(result, missingId, "references[1]");
        _nextCalled.ShouldBeFalse();
    }

    private static void AssertMissing(Result<EntityDefinition> result, Guid missingId, string path)
    {
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>();
        error.Message.ShouldContain(missingId.ToString());
        error.Path.ShouldBe(path);
    }

    private Task<Result<EntityDefinition>> NextAsync(CancellationToken _)
    {
        _nextCalled = true;
        return Task.FromResult(Result.Ok(new EntityDefinition(fields: null) { DisplayName = "Test" }));
    }

    private void SetupGrain(Guid relatedId, Mock<IEntityDefinitionGrain> grainMock, EntityDefinitionGrainDto? dto)
    {
        _grains.SetupGrain(relatedId, grainMock.Object);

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