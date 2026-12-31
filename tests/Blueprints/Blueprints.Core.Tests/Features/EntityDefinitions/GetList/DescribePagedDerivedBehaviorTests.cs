using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;
using Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.GetList;

[TestFixture]
public class DescribePagedDerivedBehaviorTests
{
    private InheritanceRepositoryFixture _stored = null!;

    [SetUp]
    public void SetUp() => _stored = new InheritanceRepositoryFixture();

    [Test]
    public async Task Handle_Bases_ShouldNameEveryEntityBasedOnThem()
    {
        // Arrange
        var party = _stored.Store("Party");
        var person = _stored.Store("Person", party.Id);
        _stored.Store("Employee", person.Id);

        // Act
        var page = await HandleAsync(party, person);

        // Assert
        DerivedNames(page.Value.Items[0]).ShouldBe(["Person", "Employee"]);
        DerivedNames(page.Value.Items[1]).ShouldBe(["Employee"]);
    }

    [Test]
    public async Task Handle_WhenTheReadFails_ShouldListTheEntitiesAsIncomplete()
    {
        // Arrange
        var party = _stored.Store("Party");
        _stored.FailDerivedReads();

        // Act
        var page = await HandleAsync(party);

        // Assert
        page.Value.Items.Single().Inheritance.IsDerivedIncomplete.ShouldBeTrue();
    }

    private Task<Result<PagedEntityDefinitions>> HandleAsync(params EntityDefinition[] items)
    {
        var sut = new DescribePagedDerivedBehavior(_stored.Reader, NullLogger<DescribePagedDerivedBehavior>.Instance);
        var page = Result.Ok(new PagedEntityDefinitions(items, items.Length));

        return sut.Handle(new GetEntityDefinitionsQuery(), Next, CancellationToken.None);

        Task<Result<PagedEntityDefinitions>> Next(CancellationToken token) => Task.FromResult(page);
    }

    private static IEnumerable<string> DerivedNames(EntityDefinition entity) =>
        entity.Inheritance.Derived.Select(NameOf);

    private static string NameOf(DerivedDefinition derived) => derived.EntityDisplayName;
}