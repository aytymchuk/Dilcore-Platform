namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;

[TestFixture]
public class InheritanceReaderTests
{
    private InheritanceRepositoryFixture _stored = null!;

    [SetUp]
    public void SetUp() => _stored = new InheritanceRepositoryFixture();

    [Test]
    public async Task ReadDerivedAsync_SeveralLevels_ShouldListNearestLevelFirstThenByName()
    {
        // Arrange
        var party = _stored.Store("Party");
        var supplier = _stored.Store("Supplier", party.Id);
        var person = _stored.Store("Person", party.Id);
        _stored.Store("Agent", supplier.Id);

        // Act
        var derived = await _stored.Reader.ReadDerivedAsync(party.Id, CancellationToken.None);

        // Assert
        derived.Value.Select(NameOf).ShouldBe([person.DisplayName, "Supplier", "Agent"]);
    }

    [Test]
    public async Task ReadDerivedAsync_Loop_ShouldListEachEntityOnce()
    {
        // Arrange
        var party = _stored.Store("Party");
        var person = _stored.Store("Person", party.Id);
        _stored.Replace(party with { ExtendsEntityId = person.Id });

        // Act
        var derived = await _stored.Reader.ReadDerivedAsync(party.Id, CancellationToken.None);

        // Assert
        derived.Value.Select(NameOf).ShouldBe(["Person"]);
    }

    [Test]
    public async Task ReadDerivedAsync_WhenAReadFails_ShouldFail()
    {
        // Arrange
        _stored.FailDerivedReads();

        // Act
        var derived = await _stored.Reader.ReadDerivedAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        derived.IsFailed.ShouldBeTrue();
    }

    private static string NameOf(EntityDefinition entity) => entity.DisplayName;
}