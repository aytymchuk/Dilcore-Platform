using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;
using Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.UpdateReference;

public class UpdateEntityReferenceHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityRelationshipGrain> _relationships = null!;
    private Mock<IMapper> _mapper = null!;
    private InheritanceRepositoryFixture _stored = null!;
    private UpdateEntityReferenceHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _relationships = new Mock<IEntityRelationshipGrain>();
        _grains.SetupRelationships(_relationships.Object);
        _mapper = new Mock<IMapper>();
        _stored = new InheritanceRepositoryFixture();
        _sut = new UpdateEntityReferenceHandler(
            _grains.Accessor, _mapper.Object, _stored.ReferenceChains);
    }

    [Test]
    public async Task Handle_WhenTheChainCannotBeRead_ShouldFailWithoutSaving()
    {
        // Arrange
        var command = CreateCommand("buyer");
        _stored.FailReadOf(command.EntityDefinitionId);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        _relationships.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Handle_ShouldSendTheNormalizedSchemaNameAndTexts()
    {
        // Arrange
        var command = CreateCommand(" Buyer");
        SetupResult(EntityDefinitionGrainResult.NotFound("missing"));

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _relationships.Verify(x => x.UpdateAsync(command.EntityDefinitionId, It.Is<UpdateEntityReferenceGrainCommand>(
            sent => sent.SchemaName == "buyer" && sent.ETag == 3
                && sent.Name == "Payer" && sent.Description == "Pays"
                && sent.ReverseName == "Bills" && sent.ReverseDescription == "To pay")));
    }

    [Test]
    public async Task Handle_WhenDataIsOutdated_ShouldReturnConflict()
    {
        // Arrange
        SetupResult(EntityDefinitionGrainResult.ETagMismatch("ETag mismatch."));

        // Act
        var result = await _sut.Handle(CreateCommand("buyer"), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>()
            .Code.ShouldBe(ProblemDetailsConstants.Conflict);
    }

    [TestCase(
        EntityDefinitionGrainResult.NameTakenCode,
        ProblemDetailsConstants.RelationshipNameTaken,
        ErrorType.Conflict)]
    [TestCase(
        EntityDefinitionGrainResult.RelatedNameTakenCode,
        ProblemDetailsConstants.RelatedRelationshipNameTaken,
        ErrorType.Conflict)]
    [TestCase(
        EntityDefinitionGrainResult.RetiredSchemaNameCode,
        ProblemDetailsConstants.RelationshipSchemaNameRetired,
        ErrorType.Validation)]
    [TestCase(
        EntityDefinitionGrainResult.RelatedRetiredSchemaNameCode,
        ProblemDetailsConstants.RelatedRelationshipSchemaNameRetired,
        ErrorType.Validation)]
    public async Task Handle_WhenARelationshipIsRefused_ShouldReturnItsOwnCode(
        string grainCode, string code, ErrorType type)
    {
        // Arrange
        SetupResult(new EntityDefinitionGrainResult { ErrorCode = grainCode, ErrorMessage = "Refused." });

        // Act
        var result = await _sut.Handle(CreateCommand("buyer"), CancellationToken.None);

        // Assert
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeAssignableTo<AppError>().ShouldNotBeNull();
        error.Code.ShouldBe(code);
        error.Type.ShouldBe(type);
        error.Message.ShouldBe("Refused.");
    }

    private void SetupResult(EntityDefinitionGrainResult result)
    {
        _relationships
            .Setup(x => x.UpdateAsync(It.IsAny<Guid>(), It.IsAny<UpdateEntityReferenceGrainCommand>()))
            .ReturnsAsync(result);
    }

    private static UpdateEntityReferenceCommand CreateCommand(string schemaName) => new()
    {
        EntityDefinitionId = Guid.CreateVersion7(),
        SchemaName = schemaName,
        ETag = 3,
        Name = "Payer",
        Description = "Pays",
        ReverseName = "Bills",
        ReverseDescription = "To pay"
    };
}