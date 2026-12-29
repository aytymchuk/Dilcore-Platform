using Shouldly;

namespace Dilcore.Blueprints.Domain.Tests.Entities;

[TestFixture]
public class NonEnglishSchemaNameTests
{
    [TestCase("Zamówienie")]
    [TestCase("Zamo\u0301wienie")]
    [TestCase("Замовлення")]
    [TestCase("订单")]
    [TestCase("Order 订单")]
    [TestCase("Room ٣")]
    public void Generate_NameWithOtherLetters_ShouldAskForASchemaName(string displayName)
    {
        // Act & Assert
        var error = Should.Throw<ArgumentException>(Generate);
        error.Message.ShouldContain("Enter a schema name");

        void Generate() => SchemaNameGenerator.Generate(displayName);
    }

    [TestCase("Price ($)", "price")]
    [TestCase("Star ⭐️ rating", "starRating")]
    [TestCase("Area m²", "areaM")]
    public void Generate_EnglishNameWithSymbols_ShouldSkipThem(string displayName, string expected)
    {
        // Act & Assert
        SchemaNameGenerator.Generate(displayName).ShouldBe(expected);
    }

    [Test]
    public void EntityDefinition_WithANonEnglishNameAndASchemaName_ShouldBeCreated()
    {
        // Act
        var entity = new Domain.Entities.EntityDefinition { DisplayName = "订单", SchemaName = "order" };

        // Assert
        entity.SchemaName.ShouldBe("order");
    }
}