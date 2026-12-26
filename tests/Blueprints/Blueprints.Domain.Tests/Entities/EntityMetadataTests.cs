namespace Dilcore.Blueprints.Domain.Tests.Entities;

public class EntityMetadataTests
{
    [Test]
    public void Tags_ShouldDefaultToEmptyList()
    {
        // Act
        var metadata = new EntityMetadata();

        // Assert
        metadata.Tags.ShouldNotBeNull();
        metadata.Tags.ShouldBeEmpty();
    }

    [Test]
    public void Tags_ShouldRetainAssignedValues()
    {
        // Act
        var metadata = new EntityMetadata
        {
            Tags = ["crm", "sales", "billing"]
        };

        // Assert
        metadata.Tags.Count.ShouldBe(3);
        metadata.Tags.ShouldContain("crm");
        metadata.Tags.ShouldContain("sales");
        metadata.Tags.ShouldContain("billing");
    }

    [Test]
    public void Should_SupportReferenceEquality_WhenSameTagsInstance()
    {
        // Act
        IReadOnlyList<string> tags = ["crm", "sales"];
        var a = new EntityMetadata { Tags = tags };
        var b = new EntityMetadata { Tags = tags };

        // Assert
        a.ShouldBe(b);
    }
}