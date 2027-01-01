namespace Dilcore.Blueprints.Domain.Tests;

[TestFixture]
public class RelationshipSchemaNamesTests
{
    [TestCase("customer", EntityReferenceType.ManyToOne, "customerId")]
    [TestCase("customer", EntityReferenceType.OneToOne, "customerId")]
    [TestCase("order", EntityReferenceType.OneToMany, "orderIds")]
    [TestCase("customerId", EntityReferenceType.ManyToOne, "customerId")]
    [TestCase("orderIds", EntityReferenceType.OneToMany, "orderIds")]
    [TestCase("orderIds", EntityReferenceType.ManyToOne, "orderId")]
    [TestCase("customerId", EntityReferenceType.OneToMany, "customerIds")]
    [TestCase("paid", EntityReferenceType.ManyToOne, "paidId")]
    [TestCase("ids", EntityReferenceType.ManyToOne, "idsId")]
    public void WithSuffix_Name_EndsAsTheCardinalitySays(string name, EntityReferenceType type, string expected)
    {
        // Act & Assert
        RelationshipSchemaNames.WithSuffix(name, type).ShouldBe(expected);
    }

    [TestCase("customerId", EntityReferenceType.ManyToOne, "customer2Id")]
    [TestCase("orderIds", EntityReferenceType.OneToMany, "order2Ids")]
    public void Numbered_Name_PutsTheNumberBeforeTheSuffix(string name, EntityReferenceType type, string expected)
    {
        // Act & Assert
        RelationshipSchemaNames.Numbered(name, 2, type).ShouldBe(expected);
    }

    [TestCase(EntityReferenceType.ManyToOne, "Id")]
    [TestCase(EntityReferenceType.OneToMany, "Ids")]
    public void WithSuffixAndNumbered_LongName_StayWithinTheLimit(EntityReferenceType type, string suffix)
    {
        // Arrange
        var name = new string('a', EntityDefinitionLimits.SchemaNameMaxLength);

        // Act
        var suffixed = RelationshipSchemaNames.WithSuffix(name, type);
        var numbered = RelationshipSchemaNames.Numbered(suffixed, 12, type);

        // Assert
        suffixed.ShouldBe(name[..(64 - suffix.Length)] + suffix);
        numbered.ShouldBe(name[..(62 - suffix.Length)] + "12" + suffix);
    }
}