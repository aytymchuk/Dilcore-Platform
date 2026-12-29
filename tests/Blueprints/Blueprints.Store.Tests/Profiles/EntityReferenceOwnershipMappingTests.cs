using Dilcore.Blueprints.Store.Profiles;

namespace Dilcore.Blueprints.Store.Tests.Profiles;

[TestFixture]
public class EntityReferenceOwnershipMappingTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var config = new MapperConfiguration(AddStoreMappingProfile, loggerFactory);
        _mapper = config.CreateMapper();
    }

    [TestCase(true)]
    [TestCase(false)]
    [TestCase(null)]
    public void Map_ShouldKeepOwnershipBothWays(bool? ownsLink)
    {
        // Arrange
        var reference = new EntityReference
        {
            SchemaName = "customer",
            ReferenceType = EntityReferenceType.ManyToOne,
            RelatedEntityDefinitionId = Guid.CreateVersion7(),
            RelatedEntitySchemaName = "customer",
            OwnsLink = ownsLink
        };

        // Act
        var document = _mapper.Map<EntityReferenceDocument>(reference);
        var restored = _mapper.Map<EntityReference>(document);

        // Assert
        document.OwnsLink.ShouldBe(ownsLink);
        restored.OwnsLink.ShouldBe(ownsLink);
    }

    [TestCase("0196f1f0-0000-7000-8000-000000000001")]
    [TestCase(null)]
    public void Map_ShouldKeepTheRelationshipIdBothWays(string? id)
    {
        // Arrange
        Guid? relationshipId = id is null ? null : Guid.Parse(id);
        var reference = CustomerSide() with { RelationshipId = relationshipId };

        // Act
        var document = _mapper.Map<EntityReferenceDocument>(reference);
        var restored = _mapper.Map<EntityReference>(document);

        // Assert
        document.RelationshipId.ShouldBe(relationshipId);
        restored.RelationshipId.ShouldBe(relationshipId);
    }

    private static EntityReference CustomerSide() => new()
    {
        SchemaName = "customer",
        ReferenceType = EntityReferenceType.ManyToOne,
        RelatedEntityDefinitionId = Guid.CreateVersion7(),
        RelatedEntitySchemaName = "customer"
    };

    private static void AddStoreMappingProfile(IMapperConfigurationExpression config) =>
        config.AddProfile<EntityDefinitionStoreMappingProfile>();
}