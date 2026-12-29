namespace Dilcore.Blueprints.Domain.Tests.Entities;

[TestFixture]
public class RelationshipCounterpartTests
{
    private static readonly Guid Source = Guid.CreateVersion7();

    [Test]
    public void FindCounterpart_TwoRelationshipsToTheSameEntity_ShouldTakeTheNamedOne()
    {
        // Arrange
        var side = Side("billing", Guid.CreateVersion7(), "billed");
        EntityReference[] others = [Side("shipped", Source, "shipping"), Side("billed", Source, "billing")];

        // Act
        var counterpart = others.FindCounterpart(side, Source, "order");

        // Assert
        counterpart!.SchemaName.ShouldBe("billed");
    }

    [Test]
    public void FindCounterpart_OldRelationship_ShouldTakeTheSideNamedAfterTheSource()
    {
        // Arrange
        var side = Side("buyer", Guid.CreateVersion7(), null);
        EntityReference[] others = [Side("order", Source, null)];

        // Act
        var counterpart = others.FindCounterpart(side, Source, "order");

        // Assert
        counterpart!.SchemaName.ShouldBe("order");
    }

    [Test]
    public void FindCounterpart_OnItself_ShouldNeverReturnTheSameSide()
    {
        // Arrange
        var side = Side("self", Source, null);
        EntityReference[] sides = [side];

        // Act
        var counterpart = sides.FindCounterpart(side, Source, "self");

        // Assert
        counterpart.ShouldBeNull();
    }

    private static EntityReference Side(string schemaName, Guid relatedId, string? reverseSchemaName) => new()
    {
        SchemaName = schemaName,
        ReferenceType = EntityReferenceType.OneToOne,
        RelatedEntityDefinitionId = relatedId,
        RelatedEntitySchemaName = "related",
        ReverseSchemaName = reverseSchemaName
    };
}