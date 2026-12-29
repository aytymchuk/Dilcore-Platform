using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.UpdateReference;

public class UpdateEntityReferenceHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityRelationshipGrain> _relationships = null!;
    private Mock<IMapper> _mapper = null!;
    private UpdateEntityReferenceHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _relationships = new Mock<IEntityRelationshipGrain>();
        _grains.SetupRelationships(_relationships.Object);
        _mapper = new Mock<IMapper>();
        _sut = new UpdateEntityReferenceHandler(_grains.Accessor, _mapper.Object);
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
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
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