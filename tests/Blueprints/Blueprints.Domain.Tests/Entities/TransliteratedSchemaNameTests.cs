using Shouldly;

namespace Dilcore.Blueprints.Domain.Tests.Entities;

[TestFixture]
public class TransliteratedSchemaNameTests
{
    [TestCase("Zamówienie", "zamowienie")]
    [TestCase("Łódź", "lodz")]
    [TestCase("Zażółć gęślą jaźń", "zazolcGeslaJazn")]
    [TestCase("Замовлення", "zamovlennya")]
    [TestCase("Юрій Їжак", "yuriyYizhak")]
    [TestCase("Щастя Євгена", "shchastyaYevhena")]
    [TestCase("Київ Ґанок", "kyyivGanok")]
    [TestCase("п'ять", "pyat")]
    [TestCase("Об’єкт", "obyekt")]
    [TestCase("Straße", "strasse")]
    [TestCase("Ærø Đorđe", "aeroDorde")]
    [TestCase("Crème Brûlée", "cremeBrulee")]
    [TestCase("Zamo\u0301wienie", "zamowienie")]
    [TestCase("Юри\u0306", "yury")]
    [TestCase("Order 订单", "order")]
    public void Generate_NameInAnyLanguage_ShouldUseTheClosestEnglishLetters(string displayName, string expected)
    {
        // Act & Assert
        SchemaNameGenerator.Generate(displayName).ShouldBe(expected);
    }

    [TestCase("订单")]
    [TestCase("😀📦")]
    public void Generate_NothingUsable_ShouldAskForASchemaName(string displayName)
    {
        // Act & Assert
        var error = Should.Throw<ArgumentException>(Generate);
        error.Message.ShouldContain("Enter a schema name");

        void Generate() => SchemaNameGenerator.Generate(displayName);
    }

    [Test]
    public void Generate_NameThatGrowsPastTheLimit_ShouldBeCut()
    {
        // Act
        var schemaName = SchemaNameGenerator.Generate(new string('щ', 40));

        // Assert
        schemaName.Length.ShouldBe(EntityDefinitionLimits.SchemaNameMaxLength);
    }

    [Test]
    public void EntityDefinition_WithAnUnconvertibleNameAndASchemaName_ShouldBeCreated()
    {
        // Act
        var entity = new Domain.Entities.EntityDefinition { DisplayName = "订单", SchemaName = "order" };

        // Assert
        entity.SchemaName.ShouldBe("order");
    }
}