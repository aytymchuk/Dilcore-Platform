using Dilcore.Blueprints.Domain.Entities.Fields;
using Dilcore.Blueprints.Store.Profiles;

namespace Dilcore.Blueprints.Store.Tests.Profiles;

[TestFixture]
public class EntityDefinitionTextMappingTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var config = new MapperConfiguration(AddStoreMappingProfile, loggerFactory);
        config.AssertConfigurationIsValid();
        _mapper = config.CreateMapper();
    }

    [Test]
    public void Map_DomainToDocumentAndBack_ShouldKeepTexts()
    {
        // Arrange
        var entity = CreateEntity();

        // Act
        var restored = _mapper.Map<EntityDefinition>(_mapper.Map<EntityDefinitionDocument>(entity));

        // Assert
        var field = (ComplexFieldDefinition)restored.Fields.Single();
        field.Description.ShouldBe("Where to ship");
        field.Fields.Single().Description.ShouldBe("The city");
        restored.References.Single().Name.ShouldBe("Buyer");
        restored.References.Single().Description.ShouldBe("Who pays");
    }

    private static EntityDefinition CreateEntity() =>
        new([CreateAddress()], [CreateBuyer()]) { DisplayName = "Order" };

    private static ComplexFieldDefinition CreateAddress() => new()
    {
        SchemaName = "address",
        DisplayName = "Address",
        Type = FieldType.Object,
        Description = "Where to ship",
        Fields = [new() { SchemaName = "city", DisplayName = "City", Type = FieldType.String, Description = "The city" }]
    };

    private static EntityReference CreateBuyer() => new()
    {
        SchemaName = "buyer",
        ReferenceType = EntityReferenceType.ManyToOne,
        RelatedEntityDefinitionId = Guid.CreateVersion7(),
        RelatedEntitySchemaName = "customer",
        Name = "Buyer",
        Description = "Who pays"
    };

    private static void AddStoreMappingProfile(IMapperConfigurationExpression config) =>
        config.AddProfile<EntityDefinitionStoreMappingProfile>();
}