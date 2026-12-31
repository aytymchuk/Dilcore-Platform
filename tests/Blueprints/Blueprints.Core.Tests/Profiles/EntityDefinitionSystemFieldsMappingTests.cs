using AutoMapper;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Core.Profiles;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Dilcore.Blueprints.Core.Tests.Profiles;

[TestFixture]
public class EntityDefinitionSystemFieldsMappingTests
{
    private IMapper _mapper = null!;

    [SetUp]
    public void SetUp()
    {
        var config = new MapperConfiguration(ConfigureProfile, NullLoggerFactory.Instance);
        _mapper = config.CreateMapper();
    }

    private static void ConfigureProfile(IMapperConfigurationExpression cfg) =>
        cfg.AddProfile<EntityDefinitionMappingProfile>();

    [Test]
    public void Map_EntityDefinition_ShouldExposeReadOnlySystemFields()
    {
        // Arrange
        var entity = new EntityDefinition { Id = Guid.CreateVersion7(), DisplayName = "Contact" };

        // Act
        var dto = _mapper.Map<EntityDefinitionDto>(entity);

        // Assert
        dto.SystemFields.Select(Describe).ShouldBe(
        [
            "id:Id:Identifier",
            "eTag:ETag:String",
            "createdAt:Created At:DateTime",
            "updatedAt:Updated At:DateTime"
        ]);
    }

    private static string Describe(FieldDefinitionDto field) =>
        $"{field.SchemaName}:{field.DisplayName}:{field.Type}";
}