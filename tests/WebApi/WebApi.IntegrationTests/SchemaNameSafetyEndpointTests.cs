using System.Text.Json;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class SchemaNameSafetyEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"names-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"names-user-{Guid.CreateVersion7():N}";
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
    public async Task RemovedFieldAddedAgain_ShouldGetANewSchemaName()
    {
        // Arrange
        var entity = await CreateAsync("Product", Field("Price", "Number"));
        var emptied = await UpdateAsync(entity, []);

        // Act
        var result = await UpdateAsync(emptied, [Field("Price", "Number")]);

        // Assert
        result.Fields.Single().SchemaName.ShouldBe("price2");
    }

    [Test]
    public async Task RemovedNestedField_ShouldBeListedAsRetired()
    {
        // Arrange
        var group = Field("Address", "Object", fields: [Field("City", "String"), Field("Zip", "String")]);
        var entity = await CreateAsync($"Store {Guid.CreateVersion7():N}", group);
        var kept = Field("Address", "Object", fields: [Field("City", "String")]);

        // Act
        var result = await UpdateAsync(entity, [kept]);

        // Assert
        result.RetiredFieldPaths.ShouldBe(["address.zip"]);
    }

    [Test]
    public async Task UpdateWithoutFields_ShouldKeepThem()
    {
        // Arrange
        var entity = await CreateAsync("Invoice", Field("Total", "Number"));

        // Act
        var result = await UpdateAsync(entity, null);

        // Assert
        result.Fields.Single().SchemaName.ShouldBe("total");
    }

    [Test]
    public async Task UpdateWithAnotherFieldType_ShouldReturn400()
    {
        // Arrange
        var entity = await CreateAsync("Ticket", Field("Code", "String"));

        // Act
        var result = await _client.SafeUpdateEntityDefinitionAsync(
            entity.Id, new UpdateEntityDefinitionDto { ETag = entity.ETag, Fields = [Field("Code", "Number")] });

        // Assert
        AssertFailed(result, 400);
    }

    [TestCase("City", "City")]
    [TestCase("City", "Замовлення")]
    public async Task RejectedNestedField_ShouldBeNamedByItsPlace(string first, string second)
    {
        // Arrange
        var entity = await CreateAsync($"Depot {Guid.CreateVersion7():N}", Field("Code", "String"));
        var group = Field("Address", "Object", fields: [Field(first, "String"), Field(second, "String")]);
        var request = new UpdateEntityDefinitionDto { ETag = entity.ETag, Fields = [Field("Code", "String"), group] };

        // Act
        var result = await _client.SafeUpdateEntityDefinitionAsync(entity.Id, request);

        // Assert
        AssertFailed(result, 400);
        ErrorKeys(result.Errors.OfType<ApiError>().Single()).ShouldBe(["fields[1].fields[1]"]);
    }

    private static IEnumerable<string> ErrorKeys(ApiError error) =>
        ((JsonElement)error.Extensions!["errors"]).EnumerateObject().Select(NameOf);

    private static string NameOf(JsonProperty property) => property.Name;

    [Test]
    public async Task NonEnglishNameWithoutASchemaName_ShouldReturn400()
    {
        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(NewCreateDto(displayName: "Замовлення"));

        // Assert
        AssertFailed(result, 400);
    }

    [Test]
    public async Task NonEnglishNameWithASchemaName_ShouldBeKeptAsTyped()
    {
        // Arrange
        var field = Field("Łódź", "String");
        field.SchemaName = "city";
        var request = NewCreateDto(displayName: "Замовлення", fields: [field]);
        request.SchemaName = "purchaseOrder";

        // Act
        var created = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        created.IsSuccess.ShouldBeTrue();
        created.Value.DisplayName.ShouldBe("Замовлення");
        created.Value.Fields.Single().SchemaName.ShouldBe("city");
    }

    [Test]
    public async Task RemovedRelationshipAddedAgain_ShouldGetNewSchemaNames()
    {
        // Arrange
        var customer = await CreateAsync($"Buyer {Guid.CreateVersion7():N}");
        var order = await CreateAsync($"Sale {Guid.CreateVersion7():N}");
        var first = await AddAsync(order.Id, Reference(customer.Id, "ManyToOne"));
        await RemoveAsync(order.Id, first.SchemaName);

        // Act
        var second = await AddAsync(order.Id, Reference(customer.Id, "ManyToOne"));

        // Assert
        second.SchemaName.ShouldNotBe(first.SchemaName);
        second.ReverseSchemaName.ShouldNotBe(first.ReverseSchemaName);
    }

    [Test]
    public async Task RemovedRelationshipNameAskedForDirectly_ShouldReturn400()
    {
        // Arrange
        var customer = await CreateAsync($"Payer {Guid.CreateVersion7():N}");
        var order = await CreateAsync($"Bill {Guid.CreateVersion7():N}");
        await AddAsync(order.Id, Reference(customer.Id, "ManyToOne", "payer"));
        await RemoveAsync(order.Id, "payerId");

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(order.Id, Reference(customer.Id, "ManyToOne", "payer"));

        // Assert
        AssertFailed(result, 400);
    }

    [TestCase("ManyToOne", "payerId")]
    [TestCase("OneToMany", "payerIds")]
    public async Task TypedRelationshipName_ShouldGetTheSuffixOfItsType(string type, string expected)
    {
        // Arrange
        var customer = await CreateAsync($"Client {Guid.CreateVersion7():N}");
        var order = await CreateAsync($"Deal {Guid.CreateVersion7():N}");

        // Act
        var side = await AddAsync(order.Id, Reference(customer.Id, type, "payer"));

        // Assert
        side.SchemaName.ShouldBe(expected);
    }

    [Test]
    public async Task RelationshipNamedLikeAField_ShouldReturn400()
    {
        // Arrange
        var customer = await CreateAsync($"Holder {Guid.CreateVersion7():N}");
        var order = await CreateAsync($"Claim {Guid.CreateVersion7():N}", Field("Payer Id", "String"));

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(order.Id, Reference(customer.Id, "ManyToOne", "payer"));

        // Assert
        AssertFailed(result, 400);
    }

    [Test]
    public async Task FieldNamedLikeARelationship_ShouldBeNumbered()
    {
        // Arrange
        var customer = await CreateAsync($"Member {Guid.CreateVersion7():N}");
        var order = await CreateAsync($"Invoice {Guid.CreateVersion7():N}");
        await AddAsync(order.Id, Reference(customer.Id, "ManyToOne", "payer"));
        var current = (await _client.SafeGetEntityDefinitionAsync(order.Id)).Value;

        // Act
        var result = await UpdateAsync(current, [Field("Payer Id", "String")]);

        // Assert
        result.Fields.Single().SchemaName.ShouldBe("payerId2");
    }

    private async Task<EntityDefinitionDto> CreateAsync(string displayName, params FieldDefinitionDto[] fields)
    {
        var request = NewCreateDto(displayName: displayName, fields: [.. fields]);
        var created = await _client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value;
    }

    private async Task<EntityDefinitionDto> UpdateAsync(EntityDefinitionDto entity, List<FieldDefinitionDto>? fields)
    {
        var request = new UpdateEntityDefinitionDto { ETag = entity.ETag, Fields = fields };
        var updated = await _client.SafeUpdateEntityDefinitionAsync(entity.Id, request);
        updated.IsSuccess.ShouldBeTrue();
        return updated.Value;
    }

    private async Task<EntityReferenceDto> AddAsync(Guid id, CreateEntityReferenceDto request)
    {
        var added = await _client.SafeAddEntityReferenceAsync(id, request);
        added.IsSuccess.ShouldBeTrue();
        return added.Value.References.Single();
    }

    private async Task RemoveAsync(Guid id, string schemaName)
    {
        var removed = await _client.SafeRemoveEntityReferenceAsync(id, schemaName);
        removed.IsSuccess.ShouldBeTrue();
    }
}