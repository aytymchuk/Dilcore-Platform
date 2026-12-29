namespace Dilcore.Blueprints.Domain.Tests.Entities;

[TestFixture]
public class EntityLinkOwnershipTests
{
    private static readonly Guid EntityId = Guid.CreateVersion7();

    [TestCase(true)]
    [TestCase(false)]
    public void IsLinkOwner_StoredValue_ShouldWinOverCardinality(bool stored)
    {
        // Arrange
        var reference = Reference(EntityReferenceType.ManyToOne, "customer", "order") with { OwnsLink = stored };

        // Act
        var isOwner = Entity(reference).IsLinkOwner(reference);

        // Assert
        isOwner.ShouldBe(stored);
    }

    [TestCase(EntityReferenceType.ManyToOne, null, true)]
    [TestCase(EntityReferenceType.OneToMany, "order", false)]
    [TestCase(EntityReferenceType.OneToOne, "order", true)]
    [TestCase(EntityReferenceType.OneToOne, null, false)]
    public void IsLinkOwner_OldReference_ShouldDeriveFromCardinalityAndReverseName(
        EntityReferenceType type,
        string? reverseSchemaName,
        bool expected)
    {
        // Arrange
        var reference = Reference(type, "customer", reverseSchemaName);

        // Act
        var isOwner = Entity(reference).IsLinkOwner(reference);

        // Assert
        isOwner.ShouldBe(expected);
    }

    [Test]
    public void IsLinkOwner_OldOneToOneSelfRelationship_ShouldGiveItToTheFirstEntry()
    {
        // Arrange
        var first = SelfReference(EntityReferenceType.OneToOne, "mentor", "mentee");
        var second = SelfReference(EntityReferenceType.OneToOne, "mentee", "mentor");
        var entity = Entity(first, second);

        // Act & Assert
        entity.IsLinkOwner(first).ShouldBeTrue();
        entity.IsLinkOwner(second).ShouldBeFalse();
    }

    [Test]
    public void IsLinkOwner_OldOneToOneSelfRelationshipWithOneName_ShouldHaveOneOwner()
    {
        // Arrange
        var first = SelfReference(EntityReferenceType.OneToOne, "employee", "employee");
        var second = SelfReference(EntityReferenceType.OneToOne, "employee", "employee");
        var entity = Entity(first, second);

        // Act
        var owners = entity.References.Count(entity.IsLinkOwner);

        // Assert
        owners.ShouldBe(1);
    }

    [Test]
    public void IsLinkOwner_OldOneToManySelfRelationship_ShouldGiveItToTheManySide()
    {
        // Arrange
        var one = SelfReference(EntityReferenceType.OneToMany, "reports", "manager");
        var many = SelfReference(EntityReferenceType.ManyToOne, "manager", "reports");
        var entity = Entity(one, many);

        // Act & Assert
        entity.IsLinkOwner(one).ShouldBeFalse();
        entity.IsLinkOwner(many).ShouldBeTrue();
    }

    private static EntityDefinition Entity(params EntityReference[] references) =>
        new(references: references) { Id = EntityId, DisplayName = "Employee" };

    private static EntityReference SelfReference(EntityReferenceType type, string schemaName, string reverseSchemaName) =>
        Reference(type, schemaName, reverseSchemaName) with { RelatedEntityDefinitionId = EntityId };

    private static EntityReference Reference(EntityReferenceType type, string schemaName, string? reverseSchemaName) =>
        new()
        {
            SchemaName = schemaName,
            ReferenceType = type,
            RelatedEntityDefinitionId = Guid.CreateVersion7(),
            RelatedEntitySchemaName = "employee",
            ReverseSchemaName = reverseSchemaName
        };
}