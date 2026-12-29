namespace Dilcore.Blueprints.Domain.Tests.Entities;

public class RelationshipIdTests
{
    private readonly EntityDefinition _entity = new() { Id = Guid.CreateVersion7(), DisplayName = "Order" };

    [Test]
    public void IdOf_StoredId_ShouldReturnIt()
    {
        // Arrange
        var id = Guid.CreateVersion7();

        // Act
        var result = _entity.IdOf(Side("buyer") with { RelationshipId = id });

        // Assert
        result.ShouldBe(id);
    }

    [Test]
    public void IdOf_NoStoredId_ShouldDeriveAStableOne()
    {
        // Arrange
        var first = _entity.IdOf(Side("buyer"));

        // Act
        var second = _entity.IdOf(Side("Buyer"));

        // Assert
        second.ShouldBe(first);
        _entity.IdOf(Side("payer")).ShouldNotBe(first);
    }

    private static EntityReference Side(string schemaName) => new()
    {
        SchemaName = schemaName,
        ReferenceType = EntityReferenceType.ManyToOne,
        RelatedEntityDefinitionId = Guid.CreateVersion7(),
        RelatedEntitySchemaName = "customer"
    };
}