using Dilcore.Blueprints.Core.Features.EntityDefinitions.RemoveReference;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.RemoveReference;

public class RemoveEntityReferenceHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IEntityDefinitionGrain> _grainMock = null!;
    private RemoveEntityReferenceHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _grainMock = new Mock<IEntityDefinitionGrain>();

        _sut = new RemoveEntityReferenceHandler(_grainFactoryMock.Object);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnSuccess()
    {
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupSuccessfulRemove(entityId);

        var command = new RemoveEntityReferenceCommand(entityId, "customer");

        var result = await _sut.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Test]
    public async Task Handle_WhenGivenNonCanonicalSchema_ShouldNormalizeAndReturnSuccess()
    {
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupSuccessfulRemove(entityId);

        var command = new RemoveEntityReferenceCommand(entityId, "Customer ");

        var result = await _sut.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _grainMock.Verify(
            x => x.RemoveReferenceAsync(It.Is<RemoveEntityReferenceGrainCommand>(c => c.SchemaName == "customer")),
            Times.Once);
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupRemoveResult(EntityDefinitionGrainResult.NotFound("Reference does not exist."));

        var result = await _sut.Handle(new RemoveEntityReferenceCommand(entityId, "customer"), CancellationToken.None);

        AssertFailedWith<NotFoundError>(result, "does not exist");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidation_ShouldMapToValidationError()
    {
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupRemoveResult(EntityDefinitionGrainResult.Validation("Reverse reference removal failed."));

        var result = await _sut.Handle(new RemoveEntityReferenceCommand(entityId, "customer"), CancellationToken.None);

        AssertFailedWith<ValidationError>(result, "Reverse reference removal failed");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsUnknownErrorCode_ShouldMapToUnexpectedError()
    {
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupRemoveResult(new EntityDefinitionGrainResult
        {
            IsSuccess = false,
            ErrorCode = "SOME_UNKNOWN_CODE",
            ErrorMessage = "Unexpected failure."
        });

        var result = await _sut.Handle(new RemoveEntityReferenceCommand(entityId, "customer"), CancellationToken.None);

        AssertFailedWith<UnexpectedError>(result, "Unexpected failure.");
    }

    private void SetupGrain(Guid entityId)
    {
        _grainFactoryMock
            .Setup(x => x.GetGrain<IEntityDefinitionGrain>(entityId))
            .Returns(_grainMock.Object);
    }

    private void SetupSuccessfulRemove(Guid entityId)
    {
        _grainMock
            .Setup(x => x.RemoveReferenceAsync(It.Is<RemoveEntityReferenceGrainCommand>(c => c.SchemaName == "customer")))
            .ReturnsAsync(EntityDefinitionGrainResult.Success(CreateGrainDto(entityId), CreateRemovedReference()));
    }

    private void SetupRemoveResult(EntityDefinitionGrainResult result)
    {
        _grainMock
            .Setup(x => x.RemoveReferenceAsync(It.IsAny<RemoveEntityReferenceGrainCommand>()))
            .ReturnsAsync(result);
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

    private static EntityReferenceGrainDto CreateRemovedReference()
    {
        return new EntityReferenceGrainDto
        {
            SchemaName = "customer",
            ReferenceType = "OneToOne",
            RelatedEntityDefinitionId = Guid.CreateVersion7(),
            RelatedEntitySchemaName = "customer"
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
