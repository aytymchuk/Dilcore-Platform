using AutoMapper;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Profiles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dilcore.Blueprints.Core.Tests.Profiles;

[TestFixture]
public class EntityDefinitionTextMappingTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        _mapper = new MapperConfiguration(AddCoreMappingProfile, loggerFactory).CreateMapper();
    }

    [Test]
    public void Map_CreateRequestToGrainCommand_ShouldCarryAllTexts()
    {
        // Arrange
        var request = new CreateEntityDefinitionDto
        {
            DisplayName = "Order",
            Fields = [new() { DisplayName = "Note", Type = "String", Description = "Free text" }],
            References = [CreateReferenceRequest()]
        };

        // Act
        var command = _mapper.Map<CreateEntityDefinitionCommand>(request);
        var grainCommand = _mapper.Map<CreateEntityDefinitionGrainCommand>(command);

        // Assert
        grainCommand.Fields.Single().Description.ShouldBe("Free text");
        AssertTexts(grainCommand.References.Single());
    }

    [Test]
    public void Map_SideThroughAnEntityInBetween_ShouldCarryWhereItLeads()
    {
        // Arrange
        var far = new LinkedEntity(Guid.CreateVersion7(), "Product");
        var side = new EntityReference
        {
            SchemaName = "lines",
            ReferenceType = EntityReferenceType.OneToMany,
            RelatedEntityDefinitionId = Guid.CreateVersion7(),
            RelatedEntitySchemaName = "orderProduct",
            Related = new RelatedSide { EntityDisplayName = "Order product", LeadsTo = far }
        };

        // Act
        var dto = _mapper.Map<EntityReferenceDto>(side);

        // Assert
        dto.LeadsTo!.EntityId.ShouldBe(far.EntityId);
        dto.LeadsTo.EntityDisplayName.ShouldBe("Product");
    }

    [Test]
    public void Map_UpdateWithoutFields_ShouldStayWithoutThemAtBothSteps()
    {
        // Arrange
        var request = new UpdateEntityDefinitionDto { Fields = null };

        // Act
        var command = _mapper.Map<UpdateEntityDefinitionCommand>(request);
        var grainCommand = _mapper.Map<UpdateEntityDefinitionGrainCommand>(
            new UpdateEntityDefinitionCommand { Id = Guid.CreateVersion7(), ETag = 1, Fields = null });

        // Assert
        command.Fields.ShouldBeNull();
        grainCommand.Fields.ShouldBeNull();
    }

    [Test]
    public void Map_UpdateWithAnEmptyFieldList_ShouldStayEmptyAtBothSteps()
    {
        // Arrange
        var request = new UpdateEntityDefinitionDto { Fields = [] };

        // Act
        var command = _mapper.Map<UpdateEntityDefinitionCommand>(request);
        var grainCommand = _mapper.Map<UpdateEntityDefinitionGrainCommand>(
            new UpdateEntityDefinitionCommand { Id = Guid.CreateVersion7(), ETag = 1, Fields = [] });

        // Assert
        command.Fields.ShouldNotBeNull().ShouldBeEmpty();
        grainCommand.Fields.ShouldNotBeNull().ShouldBeEmpty();
    }

    private static void AssertTexts(EntityReferenceGrainParameter reference)
    {
        reference.Name.ShouldBe("Buyer");
        reference.Description.ShouldBe("Who pays");
        reference.RequestedReverseSchemaName.ShouldBe("paidOrders");
        reference.ReverseName.ShouldBe("Paid orders");
        reference.ReverseDescription.ShouldBe("Orders to pay");
    }

    [Test]
    public void Map_AddReferenceRequest_ShouldCarryAllTexts()
    {
        // Act
        var command = _mapper.Map<AddEntityReferenceCommand>(CreateReferenceRequest());

        // Assert
        command.Name.ShouldBe("Buyer");
        command.Description.ShouldBe("Who pays");
        command.ReverseSchemaName.ShouldBe("paidOrders");
        command.ReverseName.ShouldBe("Paid orders");
        command.ReverseDescription.ShouldBe("Orders to pay");
    }

    [Test]
    public void Map_BlankTexts_ShouldBecomeNull()
    {
        // Arrange
        var request = CreateReferenceRequest();
        request.Name = " ";
        request.ReverseDescription = "";

        // Act
        var command = _mapper.Map<AddEntityReferenceCommand>(request);

        // Assert
        command.Name.ShouldBeNull();
        command.ReverseDescription.ShouldBeNull();
    }

    [Test]
    public void Map_GrainDtoToResponse_ShouldReturnAllValues()
    {
        // Arrange
        var entity = _mapper.Map<EntityDefinition>(CreateGrainDto()).References.Single() with
        {
            Related = new RelatedSide { EntityDisplayName = "Customer", Name = "Orders", Description = "All orders" }
        };

        // Act
        var dto = _mapper.Map<EntityReferenceDto>(entity);

        // Assert
        dto.Name.ShouldBe("Buyer");
        dto.Description.ShouldBe("Who pays");
        dto.ReverseSchemaName.ShouldBe("order");
        dto.RelatedEntityDisplayName.ShouldBe("Customer");
        dto.ReverseName.ShouldBe("Orders");
        dto.ReverseDescription.ShouldBe("All orders");
    }

    private static CreateEntityReferenceDto CreateReferenceRequest() => new()
    {
        ReferenceType = "ManyToOne",
        RelatedEntityDefinitionId = Guid.CreateVersion7(),
        Name = "Buyer",
        Description = "Who pays",
        ReverseSchemaName = "paidOrders",
        ReverseName = "Paid orders",
        ReverseDescription = "Orders to pay"
    };

    private static EntityDefinitionGrainDto CreateGrainDto() => new()
    {
        SchemaName = "order",
        DisplayName = "Order",
        References =
        [
            new()
            {
                SchemaName = "buyer",
                ReferenceType = "ManyToOne",
                RelatedEntitySchemaName = "customer",
                ReverseSchemaName = "order",
                Name = "Buyer",
                Description = "Who pays"
            }
        ]
    };

    private static void AddCoreMappingProfile(IMapperConfigurationExpression config) =>
        config.AddProfile<EntityDefinitionMappingProfile>();
}