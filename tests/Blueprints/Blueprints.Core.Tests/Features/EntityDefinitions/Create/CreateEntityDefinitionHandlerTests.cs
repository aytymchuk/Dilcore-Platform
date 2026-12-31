using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Create;

public class CreateEntityDefinitionHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityRelationshipGrain> _relationshipsMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private InheritanceRepositoryFixture _stored = null!;
    private CreateEntityDefinitionHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _relationshipsMock = new Mock<IEntityRelationshipGrain>();
        _mapperMock = new Mock<IMapper>();
        _stored = new InheritanceRepositoryFixture();

        _sut = new CreateEntityDefinitionHandler(
            _grains.Accessor, _mapperMock.Object, _stored.TakenNames, _stored.ReferenceChains);
    }

    [Test]
    public async Task Handle_WhenDisplayNameIsEmpty_ShouldReturnValidationError()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "",
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Message.ShouldContain("DisplayName is required");
        _grains.VerifyRelationshipsNeverCalled();
    }

    [Test]
    public async Task Handle_WhenDisplayNameIsWhitespace_ShouldReturnValidationError()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "   ",
            Fields = []
        };

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>();
    }

    [TestCase(EntityDefinitionGrainResult.NameTakenCode, ProblemDetailsConstants.RelationshipNameTaken)]
    [TestCase(EntityDefinitionGrainResult.RelatedNameTakenCode, ProblemDetailsConstants.RelatedRelationshipNameTaken)]
    [TestCase(
        EntityDefinitionGrainResult.RetiredSchemaNameCode,
        ProblemDetailsConstants.RelationshipSchemaNameRetired)]
    [TestCase(
        EntityDefinitionGrainResult.RelatedRetiredSchemaNameCode,
        ProblemDetailsConstants.RelatedRelationshipSchemaNameRetired)]
    public async Task Handle_WhenARelationshipIsRefused_ShouldReturnItsOwnCode(string grainCode, string code)
    {
        // Arrange
        SetupGrainFactory();
        SetupCreateResult(new EntityDefinitionGrainResult { ErrorCode = grainCode, ErrorMessage = "Refused." });

        // Act
        var result = await _sut.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeAssignableTo<AppError>().ShouldNotBeNull().Code.ShouldBe(code);
    }

    [Test]
    public async Task Handle_WhenGrainSucceeds_ShouldReturnMappedEntity()
    {
        // Arrange
        var grainId = Guid.CreateVersion7();
        var dto = CreateGrainDto(grainId);
        var expectedEntity = new EntityDefinition(fields: null) { Id = grainId, SchemaName = "myEntity", DisplayName = "My Entity" };

        SetupGrainFactory();
        SetupCreateResult(EntityDefinitionGrainResult.Success(dto));
        SetupCreateMapping(dto, expectedEntity);

        // Act
        var result = await _sut.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(expectedEntity);
    }

    [Test]
    public async Task Handle_WhenGrainReturnsValidationError_ShouldMapToValidationError()
    {
        // Arrange
        SetupGrainFactory();
        SetupCreateResult(EntityDefinitionGrainResult.Validation("Invalid field type."));

        // Act
        var result = await _sut.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Message.ShouldBe("Invalid field type.");
    }

    [Test]
    public async Task Handle_WhenGrainReturnsAlreadyExists_ShouldMapToConflictError()
    {
        // Arrange
        SetupGrainFactory();
        SetupCreateResult(EntityDefinitionGrainResult.AlreadyExists("Entity definition already exists."));

        // Act
        var result = await _sut.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>().Message.ShouldContain("already exists");
    }

    [Test]
    public async Task Handle_WhenGrainNamesTheRejectedField_ShouldKeepItsPath()
    {
        // Arrange
        SetupGrainFactory();
        SetupCreateResult(EntityDefinitionGrainResult.Validation("Taken.", "fields[1]"));

        // Act
        var result = await _sut.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Path.ShouldBe("fields[1]");
    }

    [TestCase(EntityDefinitionGrainResult.NameTakenCode)]
    [TestCase(EntityDefinitionGrainResult.RelatedRetiredSchemaNameCode)]
    [TestCase(EntityDefinitionGrainResult.ValidationErrorCode)]
    public async Task Handle_WhenTheRefusalIsAboutAReference_ShouldKeepItsPath(string grainCode)
    {
        // Arrange
        SetupGrainFactory();
        SetupCreateResult(new EntityDefinitionGrainResult { ErrorCode = grainCode, ErrorPath = "references[1]" });

        // Act
        var result = await _sut.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeAssignableTo<AppError>()!.Path.ShouldBe("references[1]");
    }

    [Test]
    public async Task Handle_WhenTheBaseCannotBeRead_ShouldNotCreate()
    {
        // Arrange
        var baseId = Guid.CreateVersion7();
        _stored.FailReadOf(baseId);

        // Act
        var result = await _sut.Handle(CreateCommand() with { ExtendsEntityId = baseId }, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        _grains.VerifyRelationshipsNeverCalled();
    }

    [Test]
    public async Task Handle_WhenARelatedChainCannotBeRead_ShouldNotCreate()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        _stored.FailReadOf(relatedId);
        SetupMappedReference(relatedId);

        // Act
        var result = await _sut.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        _grains.VerifyRelationshipsNeverCalled();
    }

    private void SetupGrainFactory()
    {
        _grains.SetupRelationships(_relationshipsMock.Object);
    }

    private void SetupCreateResult(EntityDefinitionGrainResult result)
    {
        _relationshipsMock
            .Setup(x => x.CreateEntityAsync(It.IsAny<Guid>(), It.IsAny<CreateEntityDefinitionGrainCommand>()))
            .ReturnsAsync(result);
        _mapperMock
            .Setup(x => x.Map<CreateEntityDefinitionGrainCommand>(It.IsAny<CreateEntityDefinitionCommand>()))
            .Returns(new CreateEntityDefinitionGrainCommand { DisplayName = "My Entity", Fields = [] });
    }

    private void SetupMappedReference(Guid relatedId)
    {
        var reference = new EntityReferenceGrainParameter
        {
            RelatedEntityDefinitionId = relatedId,
            ReferenceType = "ManyToOne"
        };
        _mapperMock
            .Setup(x => x.Map<CreateEntityDefinitionGrainCommand>(It.IsAny<CreateEntityDefinitionCommand>()))
            .Returns(new CreateEntityDefinitionGrainCommand
            {
                DisplayName = "My Entity",
                Fields = [],
                References = [reference]
            });
    }

    private void SetupCreateMapping(EntityDefinitionGrainDto dto, EntityDefinition expectedEntity)
    {
        _mapperMock
            .Setup(x => x.Map<EntityDefinition>(dto))
            .Returns(expectedEntity);
    }

    private static CreateEntityDefinitionCommand CreateCommand()
    {
        return new CreateEntityDefinitionCommand
        {
            DisplayName = "My Entity",
            Fields = []
        };
    }

    private static EntityDefinitionGrainDto CreateGrainDto(Guid grainId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = grainId,
            SchemaName = "myEntity",
            DisplayName = "My Entity",
            ETag = 1,
            Fields = [],
            References = [],
            Tags = []
        };
    }
}