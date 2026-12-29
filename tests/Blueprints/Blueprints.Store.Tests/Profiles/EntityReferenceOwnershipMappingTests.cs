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

    private static void AddStoreMappingProfile(IMapperConfigurationExpression config) =>
        config.AddProfile<EntityDefinitionStoreMappingProfile>();
}