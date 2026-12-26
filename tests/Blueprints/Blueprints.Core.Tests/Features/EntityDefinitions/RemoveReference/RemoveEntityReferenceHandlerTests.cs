using Dilcore.Blueprints.Core.Features.EntityDefinitions.RemoveReference;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.RemoveReference;

public class RemoveEntityReferenceHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _grainMock = null!;
    private RemoveEntityReferenceHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _grainMock = new Mock<IEntityDefinitionGrain>();

        _sut = new RemoveEntityReferenceHandler(_grains.Accessor);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnSuccess()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupSuccessfulRemove(entityId);

        var command = new RemoveEntityReferenceCommand(entityId, "customer");

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenGivenNonCanonicalSchema_ShouldNormalizeAndReturnSuccess()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupSuccessfulRemove(entityId);

        var command = new RemoveEntityReferenceCommand(entityId, "Customer ");

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _grainMock.Verify(
            x => x.RemoveReferenceAsync(It.Is<RemoveEntityReferenceGrainCommand>(c => c.SchemaName == "customer")),
            Times.Once);
    }

    [Test]
    public async Task Handle_WhenGrainReturnsNotFound_ShouldMapToNotFoundError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupRemoveResult(EntityDefinitionGrainResult.NotFound("Reference does not exist."));

        // Act
        var result = await _sut.Handle(new RemoveEntityReferenceCommand(entityId, "customer"), CancellationToken.None);

        // Assert
        AssertFailedWith<NotFoundError>(result, "does not exist");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidation_ShouldMapToValidationError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupRemoveResult(EntityDefinitionGrainResult.Validation("Reverse reference removal failed."));

        // Act
        var result = await _sut.Handle(new RemoveEntityReferenceCommand(entityId, "customer"), CancellationToken.None);

        // Assert
        AssertFailedWith<ValidationError>(result, "Reverse reference removal failed");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsUnknownErrorCode_ShouldMapToUnexpectedError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId);
        SetupRemoveResult(new EntityDefinitionGrainResult
        {
            IsSuccess = false,
            ErrorCode = "SOME_UNKNOWN_CODE",
            ErrorMessage = "Unexpected failure."
        });

        // Act
        var result = await _sut.Handle(new RemoveEntityReferenceCommand(entityId, "customer"), CancellationToken.None);

        // Assert
        AssertFailedWith<UnexpectedError>(result, "Unexpected failure.");
    }

    private void SetupGrain(Guid entityId)
    {
        _grains.SetupGrain(entityId, _grainMock.Object);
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
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<TError>().Message.ShouldContain(messageFragment);
    }
}