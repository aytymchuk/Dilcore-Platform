using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;

[TestFixture]
public class ReferenceChainReaderTests
{
    private InheritanceRepositoryFixture _stored = null!;

    [SetUp]
    public void SetUp() => _stored = new InheritanceRepositoryFixture();

    [Test]
    public async Task ReadPairAsync_ShouldTakeTheSidesOfBasesAndDerivedEntitiesOfBoth()
    {
        // Arrange
        var party = _stored.Store("Party", references: Side("Owner"));
        var contact = _stored.Store("Contact", party.Id, references: Side("Own"));
        var person = _stored.Store("Person", contact.Id, references: Side("Employer"));
        var company = _stored.Store("Company", references: Side("Staff"));

        // Act
        var chains = await _stored.ReferenceChains.ReadPairAsync(contact.Id, company.Id, CancellationToken.None);

        // Assert
        chains.Value.Own.BaseIds.ShouldBe([party.Id]);
        chains.Value.Own.DerivedIds.ShouldBe([person.Id]);
        chains.Value.Own.Taken.Select(Describe).ShouldBe(["Party:Owner:False", "Person:Employer:True"]);
        chains.Value.Related.Taken.ShouldBeEmpty();
    }

    [Test]
    public async Task ReadPairAsync_ShouldTakeTheFieldNamesAlongTheChain()
    {
        // Arrange
        var party = _stored.Store("Party", field: "code");
        var contact = _stored.Store("Contact", party.Id, "email");
        _stored.Store("Person", contact.Id, "born");
        var company = _stored.Store("Company", field: "vat");

        // Act
        var chains = await _stored.ReferenceChains.ReadPairAsync(contact.Id, company.Id, CancellationToken.None);

        // Assert
        chains.Value.Own.Fields.Select(SchemaNameOf).ShouldBe(["code", "born"]);
        chains.Value.Related.Fields.ShouldBeEmpty();
    }

    [Test]
    public async Task ReadPairAsync_ShouldTakeTheRemovedRelationshipNamesAlongTheChain()
    {
        // Arrange
        var party = _stored.Store("Party");
        _stored.Replace(party with { RetiredReferenceSchemaNames = ["customerId"] });
        var contact = _stored.Store("Contact", party.Id);
        var company = _stored.Store("Company");

        // Act
        var chains = await _stored.ReferenceChains.ReadPairAsync(contact.Id, company.Id, CancellationToken.None);

        // Assert
        var removed = chains.Value.Own.Fields.Single();
        removed.SchemaName.ShouldBe("customerId");
        removed.IsRelationship.ShouldBeTrue();
        removed.IsRetired.ShouldBeTrue();
    }

    [Test]
    public async Task ReadPairAsync_WhenAnEntityCannotBeRead_ShouldFail()
    {
        // Arrange
        var contact = _stored.Store("Contact");
        var relatedId = Guid.CreateVersion7();
        _stored.FailReadOf(relatedId);

        // Act
        var chains = await _stored.ReferenceChains.ReadPairAsync(contact.Id, relatedId, CancellationToken.None);

        // Assert
        chains.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task ReadForSideAsync_ShouldReadTheChainsOfBothSides()
    {
        // Arrange
        var vendor = _stored.Store("Vendor", references: Side("Supplies"));
        var company = _stored.Store("Company");
        _stored.Store("Supplier", company.Id, references: Side("Contract"));
        var person = _stored.Store("Person", vendor.Id, references: Side("Employer", company.Id));

        // Act
        var chains = await _stored.ReferenceChains.ReadForSideAsync(person.Id, "EMPLOYER", CancellationToken.None);

        // Assert
        chains.Value.Own.Taken.Select(Describe).ShouldBe(["Vendor:Supplies:False"]);
        chains.Value.Related.Taken.Select(Describe).ShouldBe(["Supplier:Contract:True"]);
    }

    [Test]
    public async Task ReadForSideAsync_MissingSide_ShouldTakeNothing()
    {
        // Arrange
        var person = _stored.Store("Person");

        // Act
        var chains = await _stored.ReferenceChains.ReadForSideAsync(person.Id, "employer", CancellationToken.None);

        // Assert
        chains.Value.ShouldBe(ReferenceChains.None);
    }

    [Test]
    public async Task ReadForCreateAsync_ShouldGiveEachReferenceTheChainsOfBothSides()
    {
        // Arrange
        var contact = _stored.Store("Contact", references: Side("Employer"));
        var company = _stored.Store("Company");

        // Act
        var references = await _stored.ReferenceChains.ReadForCreateAsync(
            contact.Id, [Parameter(company.Id)], CancellationToken.None);

        // Assert
        references.Value.Single().Chain.BaseIds.ShouldBe([contact.Id]);
        references.Value.Single().Chain.Taken.Select(Describe).ShouldBe(["Contact:Employer:False"]);
        references.Value.Single().RelatedChain.Taken.ShouldBeEmpty();
    }

    [Test]
    public async Task ReadForCreateAsync_WhenATargetCannotBeRead_ShouldFail()
    {
        // Arrange
        var targetId = Guid.CreateVersion7();
        _stored.FailReadOf(targetId);

        // Act
        var references = await _stored.ReferenceChains.ReadForCreateAsync(
            null, [Parameter(targetId)], CancellationToken.None);

        // Assert
        references.IsFailed.ShouldBeTrue();
    }

    private static EntityReference Side(string name, Guid? relatedId = null) => new()
    {
        SchemaName = name.ToLowerInvariant(),
        Name = name,
        ReferenceType = EntityReferenceType.ManyToOne,
        RelatedEntityDefinitionId = relatedId ?? Guid.CreateVersion7(),
        RelatedEntitySchemaName = "other"
    };

    private static EntityReferenceGrainParameter Parameter(Guid targetId) =>
        new() { ReferenceType = "ManyToOne", RelatedEntityDefinitionId = targetId };

    private static string Describe(TakenReferenceName side) =>
        $"{side.OwnerDisplayName}:{side.Name}:{side.IsOwnerDerived}";

    private static string SchemaNameOf(Dilcore.Blueprints.Actors.Abstractions.TakenFieldName name) => name.SchemaName;
}