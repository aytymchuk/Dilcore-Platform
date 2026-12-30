using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Behaviors;

[TestFixture]
public class DescribeInheritanceBehaviorTests
{
    private InheritanceRepositoryFixture _stored = null!;

    [SetUp]
    public void SetUp() => _stored = new InheritanceRepositoryFixture();

    [Test]
    public async Task Handle_ShouldAddBasesNearestFirstAndDerivedEntities()
    {
        // Arrange
        var party = _stored.Store("Party", field: "code");
        var contact = _stored.Store("Contact", party.Id, "email");
        var person = _stored.Store("Person", contact.Id);
        _stored.Store("Employee", person.Id);

        // Act
        var result = await SendQueryAsync(person);

        // Assert
        var inheritance = result.Value.Inheritance;
        inheritance.Chain.Bases.Select(NameOf).ShouldBe(["Contact", "Party"]);
        inheritance.Chain.IsIncomplete.ShouldBeFalse();
        inheritance.Derived.Select(LinkedNameOf).ShouldBe(["Employee"]);
    }

    [Test]
    public async Task Handle_DerivedAtSeveralLevels_ShouldSayWhatEachIsBasedOn()
    {
        // Arrange
        var contact = _stored.Store("Contact");
        var person = _stored.Store("Person", contact.Id);
        _stored.Store("Employee", person.Id);

        // Act
        var result = await SendQueryAsync(contact);

        // Assert
        var derived = result.Value.Inheritance.Derived;
        derived.Select(BaseIdOf).ShouldBe([contact.Id, person.Id]);
    }

    [Test]
    public async Task Handle_BaseWithARelationship_ShouldDescribeItAsTheBase()
    {
        // Arrange
        var company = _stored.Store("Company");
        var contact = _stored.Store("Contact", references: Side("employer", company.Id));
        var person = _stored.Store("Person", contact.Id);

        // Act
        var result = await SendQueryAsync(person);

        // Assert
        var side = result.Value.Inheritance.Chain.Bases.Single().References.Single();
        side.RelationshipId.ShouldBe(contact.IdOf(side));
        side.Related!.EntityDisplayName.ShouldBe("Company");
    }

    [Test]
    public async Task Handle_QueryWhenABaseCannotBeRead_ShouldSucceedAsIncomplete()
    {
        // Arrange
        var baseId = Guid.CreateVersion7();
        var person = _stored.Store("Person", baseId);
        _stored.FailReadOf(baseId);

        // Act
        var result = await SendQueryAsync(person);

        // Assert
        result.Value.Inheritance.Chain.IsIncomplete.ShouldBeTrue();
        result.Value.Inheritance.Chain.Bases.ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_WhenTheRelationshipsOfABaseCannotBeDescribed_ShouldSucceedAsIncomplete()
    {
        // Arrange
        var company = _stored.Store("Company");
        var contact = _stored.Store("Contact", references: Side("employer", company.Id));
        var person = _stored.Store("Person", contact.Id);
        _stored.FailReadsOfMany();

        // Act
        var result = await SendQueryAsync(person);

        // Assert
        result.Value.Inheritance.Chain.IsIncomplete.ShouldBeTrue();
        result.Value.Inheritance.Chain.Bases.Single().References.Single().RelationshipId.ShouldNotBeNull();
    }

    [Test]
    public async Task Handle_QueryWhenDerivedEntitiesCannotBeRead_ShouldFail()
    {
        // Arrange
        var person = _stored.Store("Person");
        _stored.FailDerivedReads();

        // Act
        var result = await SendQueryAsync(person);

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_CommandWhenDerivedEntitiesCannotBeRead_ShouldKeepTheSavedSuccess()
    {
        // Arrange
        var contact = _stored.Store("Contact");
        var person = _stored.Store("Person", contact.Id);
        _stored.FailDerivedReads();
        var command = new UpdateEntityDefinitionCommand { Id = person.Id, ETag = 1 };

        // Act
        var result = await SendAsync(command, Result.Ok(person));

        // Assert
        result.Value.Inheritance.Chain.Bases.Select(NameOf).ShouldBe(["Contact"]);
        result.Value.Inheritance.Derived.ShouldBeEmpty();
        result.Value.Inheritance.IsDerivedIncomplete.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenNextFails_ShouldNotReadAnything()
    {
        // Arrange
        var failure = Result.Fail<EntityDefinition>("failed");

        // Act
        var result = await SendAsync(new GetEntityDefinitionQuery(Guid.CreateVersion7()), failure);

        // Assert
        result.ShouldBe(failure);
        _stored.Repository.VerifyNoOtherCalls();
    }

    private Task<Result<EntityDefinition>> SendQueryAsync(EntityDefinition entity) =>
        SendAsync(new GetEntityDefinitionQuery(entity.Id), Result.Ok(entity));

    private Task<Result<EntityDefinition>> SendAsync<TRequest>(TRequest request, Result<EntityDefinition> response)
        where TRequest : notnull
    {
        var sut = new DescribeInheritanceBehavior<TRequest>(
            _stored.Reader,
            new RelationshipDescriber(_stored.Repository.Object),
            NullLogger<DescribeInheritanceBehavior<TRequest>>.Instance);
        return sut.Handle(request, Next, CancellationToken.None);

        Task<Result<EntityDefinition>> Next(CancellationToken token) => Task.FromResult(response);
    }

    private static string NameOf(EntityDefinition entity) => entity.DisplayName;

    private static string LinkedNameOf(DerivedDefinition entity) => entity.EntityDisplayName;

    private static Guid? BaseIdOf(DerivedDefinition entity) => entity.BasedOnEntityId;

    private static EntityReference Side(string schemaName, Guid relatedId) => new()
    {
        SchemaName = schemaName,
        ReferenceType = EntityReferenceType.ManyToOne,
        RelatedEntityDefinitionId = relatedId,
        RelatedEntitySchemaName = "company"
    };
}