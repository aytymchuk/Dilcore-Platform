using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Update;

public class UpdateEntityDefinitionHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IEntityDefinitionGrain> _grainMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private UpdateEntityDefinitionHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _grainMock = new Mock<IEntityDefinitionGrain>();
        _mapperMock = new Mock<IMapper>();

        _sut = new UpdateEntityDefinitionHandler(_grainFactoryMock.Object, _mapperMock.Object);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnMappedEntity()
    {
        var entityId = Guid.CreateVersion7();
        var dto = CreateGrainDto(entityId);
        var expectedEntity = new EntityDefinition(fields: null) { Id = entityId, SchemaName = "myEntity", DisplayName = "My Entity" };

        SetupGrain(entityId);
        SetupUpdateResult(EntityDefinitionGrainResult.Success(dto));
        SetupUpdateMapping(dto, expectedEntity);

        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(expectedEntity);
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        var entityId = Guid.CreateVersion7();

        SetupFailedUpdate(entityId, EntityDefinitionGrainResult.NotFound("Entity definition does not exist."));

        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        AssertFailedWith<NotFoundError>(result, "does not exist");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsETagMismatch_ShouldMapToConflictError()
    {
        var entityId = Guid.CreateVersion7();

        SetupFailedUpdate(entityId, EntityDefinitionGrainResult.ETagMismatch("ETag mismatch."));

        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        AssertFailedWith<ConflictError>(result, "ETag");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidationError_ShouldMapToValidationError()
    {
        var entityId = Guid.CreateVersion7();

        SetupFailedUpdate(entityId, EntityDefinitionGrainResult.Validation("Invalid field type."));

        var result = await _sut.Handle(CreateCommand(entityId), CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Should().BeOfType<ValidationError>()
            .Which.Message.Should().Be("Invalid field type.");
    }

    private void SetupFailedUpdate(Guid entityId, EntityDefinitionGrainResult result)
    {
        SetupGrain(entityId);
        SetupUpdateResult(result);
        SetupCommandMapping();
    }

    private void SetupGrain(Guid entityId)
    {
        _grainFactoryMock
            .Setup(x => x.GetGrain<IEntityDefinitionGrain>(entityId))
            .Returns(_grainMock.Object);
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
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Should().BeOfType<TError>()
            .Which.Message.Should().Contain(messageFragment);
    }
}
