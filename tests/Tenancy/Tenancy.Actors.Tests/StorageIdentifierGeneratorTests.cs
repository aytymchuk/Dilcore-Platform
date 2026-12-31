using Shouldly;

namespace Dilcore.Tenancy.Actors.Tests;

[TestFixture]
public class StorageIdentifierGeneratorTests
{
    [Test]
    public void Generate_SamePrefixAndSameLastFourChars_ProducesDifferentIdentifiers()
    {
        // Arrange
        var firstId = Guid.Parse("01960000-0000-7000-8000-aaaaaaaa1234");
        var secondId = Guid.Parse("01960000-0000-7000-8000-bbbbbbbb1234");

        // Act
        var first = StorageIdentifierGenerator.Generate("Acme Alpha", firstId);
        var second = StorageIdentifierGenerator.Generate("Acme Beta", secondId);

        // Assert
        first.ShouldBe("acme-aaaaaaaa1234");
        second.ShouldBe("acme-bbbbbbbb1234");
        first.ShouldNotBe(second);
    }

    [Test]
    public void Generate_ShortDisplayName_UsesAllAlphanumericChars()
    {
        // Arrange
        var id = Guid.Parse("01960000-0000-7000-8000-112233445566");

        // Act
        var identifier = StorageIdentifierGenerator.Generate("A!", id);

        // Assert
        identifier.ShouldBe("a-112233445566");
    }

    [Test]
    public void Generate_DisplayNameWithSymbols_StripsNonAlphanumericAndLowercases()
    {
        // Arrange
        var id = Guid.Parse("01960000-0000-7000-8000-abcdef012345");

        // Act
        var identifier = StorageIdentifierGenerator.Generate("  My-Co Corp! ", id);

        // Assert
        identifier.ShouldBe("myco-abcdef012345");
    }

    [Test]
    public void Generate_NonAlphanumericDisplayName_ThrowsArgumentException()
    {
        // Arrange
        var id = Guid.CreateVersion7();

        // Act & Assert
        var exception = Should.Throw<ArgumentException>(GenerateInvalid);
        exception.Message.ShouldContain("must contain at least one alphanumeric character");

        void GenerateInvalid() => StorageIdentifierGenerator.Generate("!!!", id);
    }

    [TestCase("Blueprints")]
    [TestCase("Records")]
    [TestCase("data")]
    public void Generate_LongestDisplayNameAndDatabaseName_FitsWithinAtlasFreeLimit(string databaseName)
    {
        // Arrange
        const int atlasFreeLimitBytes = 38;
        var longestDisplayName = new string('W', 100);
        var id = Guid.Parse("ffffffff-ffff-7fff-bfff-ffffffffffff");

        // Act
        var identifier = StorageIdentifierGenerator.Generate(longestDisplayName, id);
        var physicalDatabaseName = $"{identifier}_{databaseName}";

        // Assert
        identifier.Length.ShouldBe(17);
        System.Text.Encoding.UTF8.GetByteCount(physicalDatabaseName).ShouldBeLessThanOrEqualTo(atlasFreeLimitBytes);
    }
}