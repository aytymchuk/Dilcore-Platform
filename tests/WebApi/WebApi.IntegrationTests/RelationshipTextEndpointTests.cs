using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RelationshipTextEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"text-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"text-user-{Guid.CreateVersion7():N}";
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

    [Test]
    public async Task FieldDescriptions_ShouldBeSaved_AlsoWhenNested()
    {
        // Arrange
        var city = Field("City", "String");
        city.Description = "The city";
        var address = Field("Address", "Object", fields: [city]);
        address.Description = "Where to ship";

        // Act
        var created = await _client.SafeCreateEntityDefinitionAsync(NewCreateDto(fields: [address]));

        // Assert
        var field = (await GetAsync(created.Value.Id)).Fields.Single();
        field.Description.ShouldBe("Where to ship");
        field.Fields!.Single().Description.ShouldBe("The city");
    }

    [Test]
    public async Task TwoRelationshipsBetweenTheSameEntities_ShouldKeepTheirOwnTexts()
    {
        // Arrange
        var customer = await CreateNamedAsync("Customer");
        var order = await CreateNamedAsync("Order");

        // Act
        await AddAsync(order.Id, Named(customer.Id, "billing", "Billing", "billedOrders"));
        await AddAsync(order.Id, Named(customer.Id, "shipping", "Shipping", "shippedOrders"));

        // Assert
        var sides = (await GetAsync(customer.Id)).References;
        var billed = sides.Single(side => side.SchemaName == "billedOrdersIds");
        billed.ReverseName.ShouldBe("Billing");
        billed.ReverseSchemaName.ShouldBe("billingId");
        billed.RelatedEntityDisplayName.ShouldBe(order.DisplayName);
        sides.Single(side => side.SchemaName == "shippedOrdersIds").ReverseName.ShouldBe("Shipping");
    }

    [Test]
    public async Task RelationshipFromAnEntityToItself_ShouldReturnAndEditBothSides()
    {
        // Arrange
        var person = await CreateNamedAsync("Person");
        var added = await AddAsync(person.Id, Named(person.Id, "manager", "Manager", "reports"));

        // Act
        var result = await _client.SafeUpdateEntityReferenceAsync(person.Id, "managerId", Texts(added.ETag));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var sides = (await GetAsync(person.Id)).References;
        sides.Single(side => side.SchemaName == "managerId").ReverseName.ShouldBe("Bills");
        sides.Single(side => side.SchemaName == "reportsIds").ReverseName.ShouldBe("Payer");
    }

    [Test]
    public async Task EditFromTheOtherSide_ShouldChangeBothSides()
    {
        // Arrange
        var customer = await CreateNamedAsync("Customer");
        var order = await CreateNamedAsync("Order");
        await AddAsync(order.Id, Named(customer.Id, "buyer", "Buyer", "purchases"));
        var other = await GetAsync(customer.Id);

        // Act
        var result = await _client.SafeUpdateEntityReferenceAsync(customer.Id, "purchasesIds", Texts(other.ETag));

        // Assert
        var edited = result.Value.References.Single();
        edited.Name.ShouldBe("Payer");
        edited.ReverseName.ShouldBe("Bills");
        var forward = (await GetAsync(order.Id)).References.Single();
        forward.Name.ShouldBe("Bills");
        forward.Description.ShouldBe("Bills to pay");
        forward.SchemaName.ShouldBe("buyerId");
    }

    [Test]
    public async Task Edit_WithOutdatedData_ShouldReturn409()
    {
        // Arrange
        var customer = await CreateNamedAsync("Customer");
        var order = await CreateNamedAsync("Order");
        var added = await AddAsync(order.Id, Named(customer.Id, "buyer", "Buyer", "purchases"));
        var first = await _client.SafeUpdateEntityReferenceAsync(order.Id, "buyerId", Texts(added.ETag));
        first.IsSuccess.ShouldBeTrue();

        // Act
        var result = await _client.SafeUpdateEntityReferenceAsync(order.Id, "buyerId", Texts(added.ETag));

        // Assert
        AssertFailed(result, 409);
    }

    [Test]
    public async Task List_WithoutNames_ShouldSuggestTheRelatedEntityNames()
    {
        // Arrange
        var customer = await CreateNamedAsync("Customer");
        var request = NewCreateDto(displayName: $"Listed {Guid.CreateVersion7():N}");
        request.References = [Reference(customer.Id, "ManyToOne")];
        var created = await _client.SafeCreateEntityDefinitionAsync(request);

        // Act
        var page = await _client.SafeGetEntityDefinitionsAsync(search: created.Value.DisplayName);

        // Assert
        var side = page.Value.Items.Single().References.Single();
        side.Name.ShouldBe(customer.DisplayName);
        side.ReverseName.ShouldBe(created.Value.DisplayName);
    }

    private static CreateEntityReferenceDto Named(Guid relatedId, string schemaName, string name, string reverse)
    {
        var request = Reference(relatedId, "ManyToOne", schemaName);
        request.Name = name;
        request.ReverseSchemaName = reverse;
        return request;
    }

    private static UpdateEntityReferenceDto Texts(long eTag) => new()
    {
        ETag = eTag,
        Name = "Payer",
        Description = "Pays the bill",
        ReverseName = "Bills",
        ReverseDescription = "Bills to pay"
    };

    private async Task<EntityDefinitionDto> CreateNamedAsync(string prefix)
    {
        var request = NewCreateDto(displayName: $"{prefix} {Guid.CreateVersion7():N}");
        var created = await _client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value;
    }

    private async Task<EntityDefinitionDto> AddAsync(Guid id, CreateEntityReferenceDto request)
    {
        var added = await _client.SafeAddEntityReferenceAsync(id, request);
        added.IsSuccess.ShouldBeTrue();
        return added.Value;
    }

    private async Task<EntityDefinitionDto> GetAsync(Guid id)
    {
        var entity = await _client.SafeGetEntityDefinitionAsync(id);
        entity.IsSuccess.ShouldBeTrue();
        return entity.Value;
    }
}