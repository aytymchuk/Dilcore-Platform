using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Create.Behaviors;

public class ValidateExtendsEntityBehaviorTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _extendsGrainMock = null!;
    private ValidateExtendsEntityBehavior _sut = null!;
    private bool _nextCalled;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _extendsGrainMock = new Mock<IEntityDefinitionGrain>();
        _sut = new ValidateExtendsEntityBehavior(_grains.Accessor);
        _nextCalled = false;
    }

    [Test]
    public async Task Handle_WhenExtendsEntityIdIsNull_ShouldCallNextWithoutCallingGrain()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            ExtendsEntityId = null,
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
    public async Task Handle_WhenExtendsEntityExists_ShouldCallNext()
    {
        // Arrange
        var extendsId = Guid.CreateVersion7();
        var command = CreateCommand(extendsId);

        SetupExtendsGrain(extendsId, CreateExtendsDto(extendsId));

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenExtendsEntityDoesNotExist_ShouldReturnValidationError()
    {
        // Arrange
        var extendsId = Guid.CreateVersion7();
        var command = CreateCommand(extendsId);

        SetupExtendsGrain(extendsId, null);

        // Act
        var result = await _sut.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("does not exist");
        _nextCalled.ShouldBeFalse();
    }

    private Task<Result<EntityDefinition>> NextAsync(CancellationToken _)
    {
        _nextCalled = true;
        return Task.FromResult(Result.Ok(new EntityDefinition(fields: null) { DisplayName = "Test" }));
    }

    private void SetupExtendsGrain(Guid extendsId, EntityDefinitionGrainDto? dto)
    {
        _grains.SetupGrain(extendsId, _extendsGrainMock.Object);

        _extendsGrainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync(dto);
    }

    private static CreateEntityDefinitionCommand CreateCommand(Guid extendsId)
    {
        return new CreateEntityDefinitionCommand
        {
            DisplayName = "Child Entity",
            ExtendsEntityId = extendsId,
            Fields = []
        };
    }

    private static EntityDefinitionGrainDto CreateExtendsDto(Guid extendsId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = extendsId,
            SchemaName = "baseEntity",
            DisplayName = "Base Entity"
        };
    }
}