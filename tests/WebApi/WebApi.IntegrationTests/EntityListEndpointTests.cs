using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>How the list of entities is searched, filtered and ordered.</summary>
[TestFixture]
public class EntityListEndpointTests
{
    // One per entity that CreateSearchableAsync makes, in the same order.
    private static readonly string[] SearchTerms = ["QUARTZ", "ferry (night)", "basaltRow"];

    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"list-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"list-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = _tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
    }

    [SetUp]
    public void SetUp()
    {
        var typedClient = _factory.CreateTypedClient<IBlueprintsClient>(_tenantId);
        _disposableClient = typedClient;
        _client = typedClient.Client;
    }

    [TearDown]
    public void TearDown() => _disposableClient.Dispose();

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync() => await _factory.DisposeAsync();

    [TestCase("QUARTZ")]
    [TestCase("ferry (night)")]
    [TestCase("basaltRow")]
    public async Task GetList_Search_ShouldFindByNameDescriptionAndSchemaName(string term)
    {
        // Arrange
        var created = await CreateSearchableAsync();
        var expected = created[Array.IndexOf(SearchTerms, term)];

        // Act
        var found = await _client.SafeGetEntityDefinitionsAsync(search: term);

        // Assert
        found.Value.Items.Select(IdOf).ShouldBe([expected.Id]);
        found.Value.TotalCount.ShouldBe(1);

        await DeleteAsync(created);
    }

    [Test]
    public async Task GetList_Pages_ShouldBeOrderedByNameWithoutRepeatingOrMissing()
    {
        // Arrange
        var created = await CreateOrderedAsync("order-tag", "delta", "Alpha", "charlie", "Bravo");

        // Act
        var first = await _client.SafeGetEntityDefinitionsAsync(skip: 0, take: 3, tags: "order-tag");
        var second = await _client.SafeGetEntityDefinitionsAsync(skip: 3, take: 3, tags: "order-tag");

        // Assert
        var names = first.Value.Items.Concat(second.Value.Items).Select(NameOf);
        names.ShouldBe(["Alpha", "Bravo", "charlie", "delta"]);
        second.Value.TotalCount.ShouldBe(4);

        await DeleteAsync(created);
    }

    [Test]
    public async Task GetList_Tags_ShouldAnswerAnyOfThemIgnoringCase()
    {
        // Arrange
        var sales = await CreateAsync(NewCreateDto("Lead", tags: ["Sales-any"]));
        var stock = await CreateAsync(NewCreateDto("Shelf", tags: ["stock-any"]));
        var other = await CreateAsync(NewCreateDto("Desk", tags: ["sales-any-else"]));

        // Act
        var found = await _client.SafeGetEntityDefinitionsAsync(tags: "sales-any,stock-any");

        // Assert
        found.Value.Items.Select(IdOf).ShouldBe([sales.Id, stock.Id]);
        found.Value.TotalCount.ShouldBe(2);

        await DeleteAsync(sales, stock, other);
    }

    [Test]
    public async Task GetTags_ShouldListEachTagOfTheWorkspaceOnceInOrder()
    {
        // Arrange
        var first = await CreateAsync(NewCreateDto(tags: ["beta", "Alpha"]));
        var second = await CreateAsync(NewCreateDto(tags: ["alpha", "gamma"]));
        var deleted = await CreateAsync(NewCreateDto(tags: ["gone"]));
        await DeleteAsync(deleted);

        // Act
        var tags = await _client.SafeGetEntityTagsAsync();

        // Assert
        tags.Value.Tags.Select(Lowered).ShouldBe(["alpha", "beta", "gamma"]);

        await DeleteAsync(first, second);
    }

    [Test]
    public async Task GetTags_OfAnotherWorkspace_ShouldNotBeListed()
    {
        // Arrange
        var mine = await CreateAsync(NewCreateDto(tags: ["mine-only"]));
        var otherTenant = $"list-other-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = otherTenant;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
        using var other = _factory.CreateTypedClient<IBlueprintsClient>(otherTenant);

        // Act
        var tags = await other.Client.SafeGetEntityTagsAsync();

        // Assert
        tags.Value.Tags.ShouldBeEmpty();

        _factory.FakeUser.TenantId = _tenantId;
        await DeleteAsync(mine);
    }

    [Test]
    public async Task GetList_Base_ShouldListEveryEntityBasedOnIt()
    {
        // Arrange
        var party = await CreateAsync(NewCreateDto("Party", isAbstract: true, tags: ["base-tag"]));
        var person = await CreateAsync(NewCreateDto("Person", extendsEntityId: party.Id));
        var employee = await CreateAsync(NewCreateDto("Employee", extendsEntityId: person.Id));

        // Act
        var found = await _client.SafeGetEntityDefinitionsAsync(tags: "base-tag");

        // Assert
        var row = found.Value.Items.Single();
        row.Derived.Select(DerivedNameOf).ShouldBe(["Person", "Employee"]);
        row.DerivedIncomplete.ShouldBeFalse();

        await DeleteAsync(employee, person, party);
    }

    private async Task<EntityDefinitionDto> CreateAsync(CreateEntityDefinitionDto dto)
    {
        var result = await _client.SafeCreateEntityDefinitionAsync(dto);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    // Found by the name, by the description and by the schema name.
    private async Task<EntityDefinitionDto[]> CreateSearchableAsync() =>
    [
        await CreateAsync(NewCreateDto("Quartz shipment")),
        await CreateAsync(NewCreateDto("Harbor", "Every Ferry (night) run")),
        await CreateAsync(NewCreateDto("Stone", schemaName: "basaltRow"))
    ];

    private async Task<EntityDefinitionDto[]> CreateOrderedAsync(string tag, params string[] names)
    {
        var created = new List<EntityDefinitionDto>();
        foreach (var name in names)
        {
            created.Add(await CreateAsync(NewCreateDto(name, tags: [tag])));
        }

        return created.ToArray();
    }

    private async Task DeleteAsync(params EntityDefinitionDto[] entities)
    {
        foreach (var entity in entities)
        {
            (await _client.SafeDeleteEntityDefinitionAsync(entity.Id)).IsSuccess.ShouldBeTrue();
        }
    }

    private static Guid IdOf(EntityDefinitionDto entity) => entity.Id;

    private static string NameOf(EntityDefinitionDto entity) => entity.DisplayName;

    private static string DerivedNameOf(DerivedEntityDto derived) => derived.EntityDisplayName;

    private static string Lowered(string tag) => tag.ToLowerInvariant();
}