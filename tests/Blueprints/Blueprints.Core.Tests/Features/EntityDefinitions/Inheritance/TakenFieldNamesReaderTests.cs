namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;

[TestFixture]
public class TakenFieldNamesReaderTests
{
    private InheritanceRepositoryFixture _stored = null!;

    [SetUp]
    public void SetUp() => _stored = new InheritanceRepositoryFixture();

    [Test]
    public async Task ReadForCreateAsync_SeveralLevels_ShouldTakeTheNamesOfEveryBase()
    {
        // Arrange
        var party = _stored.Store("Party", field: "code");
        var contact = _stored.Store("Contact", party.Id, "email");

        // Act
        var names = await _stored.TakenNames.ReadForCreateAsync(contact.Id, CancellationToken.None);

        // Assert
        names.Value.Select(Describe).ShouldBe(["Contact:email:False:False", "Party:code:False:False"]);
    }

    [Test]
    public async Task ReadForCreateAsync_Relationships_ShouldTakeTheActiveAndRemovedOnes()
    {
        // Arrange
        var contact = _stored.Store(
            "Contact", references: new EntityReference
            {
                SchemaName = "ownerId",
                ReferenceType = EntityReferenceType.ManyToOne,
                RelatedEntityDefinitionId = Guid.CreateVersion7(),
                RelatedEntitySchemaName = "owner"
            });
        _stored.Replace(contact with { RetiredReferenceSchemaNames = ["buyerId", "OWNERID"] });

        // Act
        var names = await _stored.TakenNames.ReadForCreateAsync(contact.Id, CancellationToken.None);

        // Assert
        names.Value.Where(x => x.IsRelationship).Select(Describe)
            .ShouldBe(["Contact:ownerId:False:False", "Contact:buyerId:False:True"]);
    }

    [Test]
    public async Task ReadForCreateAsync_MissingBase_ShouldSkipIt()
    {
        // Arrange
        var contact = _stored.Store("Contact", Guid.CreateVersion7(), "email");

        // Act
        var names = await _stored.TakenNames.ReadForCreateAsync(contact.Id, CancellationToken.None);

        // Assert
        names.Value.Select(Describe).ShouldBe(["Contact:email:False:False"]);
    }

    [Test]
    public async Task ReadForCreateAsync_WhenABaseCannotBeRead_ShouldFail()
    {
        // Arrange
        var baseId = Guid.CreateVersion7();
        _stored.FailReadOf(baseId);

        // Act
        var names = await _stored.TakenNames.ReadForCreateAsync(baseId, CancellationToken.None);

        // Assert
        names.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task ReadForUpdateAsync_ShouldTakeTheNamesOfBasesAndDerivedEntities()
    {
        // Arrange
        var party = _stored.Store("Party", field: "code");
        var contact = _stored.Store("Contact", party.Id, "email");
        var person = _stored.Store("Person", contact.Id, "born");
        _stored.Store("Employee", person.Id, "salary");

        // Act
        var names = await _stored.TakenNames.ReadForUpdateAsync(contact.Id, CancellationToken.None);

        // Assert
        names.Value.Select(Describe)
            .ShouldBe(["Party:code:False:False", "Person:born:True:False", "Employee:salary:True:False"]);
    }

    [Test]
    public async Task ReadForUpdateAsync_MissingEntity_ShouldTakeNothing()
    {
        // Act
        var names = await _stored.TakenNames.ReadForUpdateAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        names.Value.ShouldBeEmpty();
    }

    [Test]
    public async Task ReadForUpdateAsync_WhenDerivedEntitiesCannotBeRead_ShouldFail()
    {
        // Arrange
        var contact = _stored.Store("Contact");
        _stored.FailDerivedReads();

        // Act
        var names = await _stored.TakenNames.ReadForUpdateAsync(contact.Id, CancellationToken.None);

        // Assert
        names.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task ReadForCreateAsync_WithRetiredAncestorFields_ShouldIncludeTopLevelRetiredNames()
    {
        // Arrange
        var party = _stored.Store("Party", field: "code");
        _stored.Replace(party with { RetiredFieldPaths = ["legacyCode", "address.zip"] });
        var contact = _stored.Store("Contact", party.Id, "email");
        _stored.Replace(contact with { RetiredFieldPaths = ["oldEmail", "contact.fax"] });

        // Act
        var names = await _stored.TakenNames.ReadForCreateAsync(contact.Id, CancellationToken.None);

        // Assert
        names.Value.Select(Describe).ShouldBe(
        [
            "Contact:email:False:False",
            "Contact:oldEmail:False:True",
            "Party:code:False:False",
            "Party:legacyCode:False:True"
        ]);
    }

    [Test]
    public async Task ReadForUpdateAsync_WithRetiredAncestorAndDescendantFields_ShouldIncludeBoth()
    {
        // Arrange
        var party = _stored.Store("Party", field: "code");
        _stored.Replace(party with { RetiredFieldPaths = ["partyOld", "meta.tag"] });
        var contact = _stored.Store("Contact", party.Id, "email");
        var person = _stored.Store("Person", contact.Id, "born");
        _stored.Replace(person with { RetiredFieldPaths = ["nickname", "home.city"] });

        // Act
        var names = await _stored.TakenNames.ReadForUpdateAsync(contact.Id, CancellationToken.None);

        // Assert
        names.Value.Select(Describe).ShouldBe([
            "Party:code:False:False", "Party:partyOld:False:True",
            "Person:born:True:False", "Person:nickname:True:True"
        ]);
    }

    private static string Describe(TakenFieldName name) =>
        $"{name.OwnerDisplayName}:{name.SchemaName}:{name.IsOwnerDerived}:{name.IsRetired}";
}