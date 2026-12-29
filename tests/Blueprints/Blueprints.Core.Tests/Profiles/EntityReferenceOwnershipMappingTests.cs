using AutoMapper;
using Dilcore.Blueprints.Core.Profiles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dilcore.Blueprints.Core.Tests.Profiles;

[TestFixture]
public class EntityReferenceOwnershipMappingTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var config = new MapperConfiguration(AddCoreMappingProfile, loggerFactory);
        _mapper = config.CreateMapper();
    }

    [TestCase(true)]
    [TestCase(false)]
    [TestCase(null)]
    public void Map_GrainDtoToDomain_ShouldKeepReferenceOwnership(bool? ownsLink)
    {
        // Arrange
        var dto = CreateEntityWithReference(ownsLink);

        // Act
        var entity = _mapper.Map<EntityDefinition>(dto);

        // Assert
        entity.References.ShouldHaveSingleItem().OwnsLink.ShouldBe(ownsLink);
    }

    private static EntityDefinitionGrainDto CreateEntityWithReference(bool? ownsLink) =>
        new()
        {
            SchemaName = "order",
            DisplayName = "Order",
            References =
            [
                new EntityReferenceGrainDto
                {
                    SchemaName = "customer",
                    ReferenceType = "ManyToOne",
                    RelatedEntitySchemaName = "customer",
                    OwnsLink = ownsLink
                }
            ]
        };

    private static void AddCoreMappingProfile(IMapperConfigurationExpression config) =>
        config.AddProfile<EntityDefinitionMappingProfile>();
}