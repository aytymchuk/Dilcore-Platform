using AutoMapper;
using Dilcore.Blueprints.Actors.Profiles;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Domain.Entities.Fields;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests.Profiles;

[TestFixture]
public class EntityDefinitionStateTextMappingTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        _mapper = new MapperConfiguration(AddStateProfile, loggerFactory).CreateMapper();
    }

    [Test]
    public void Map_StateToDomainAndBack_ShouldKeepTexts()
    {
        // Arrange
        var state = CreateState();

        // Act
        var domain = _mapper.Map<EntityDefinition>(state);
        var restored = _mapper.Map<EntityDefinitionState>(domain);

        // Assert
        var field = restored.Fields.Single();
        field.Description.ShouldBe("Where to ship");
        field.Fields!.Single().Description.ShouldBe("The city");
        restored.References.Single().Name.ShouldBe("Buyer");
        restored.References.Single().Description.ShouldBe("Who pays");
    }

    private static EntityDefinitionState CreateState() => new()
    {
        SchemaName = "order",
        DisplayName = "Order",
        Fields = [CreateAddress()],
        References = [CreateBuyer()]
    };

    private static FieldDefinitionGrainDto CreateAddress() => new()
    {
        SchemaName = "address",
        DisplayName = "Address",
        Type = nameof(FieldType.Object),
        Description = "Where to ship",
        Fields = [new() { SchemaName = "city", DisplayName = "City", Type = "String", Description = "The city" }]
    };

    private static EntityReferenceGrainDto CreateBuyer() => new()
    {
        SchemaName = "buyer",
        ReferenceType = "ManyToOne",
        RelatedEntitySchemaName = "customer",
        Name = "Buyer",
        Description = "Who pays"
    };

    private static void AddStateProfile(IMapperConfigurationExpression config) =>
        config.AddProfile<EntityDefinitionStateMappingProfile>();
}