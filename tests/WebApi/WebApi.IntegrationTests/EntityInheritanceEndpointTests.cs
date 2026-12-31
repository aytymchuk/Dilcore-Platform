using System.Text.Json;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using FluentResults;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>What an entity gets from its base, and the field names it cannot take.</summary>
[TestFixture]
public class EntityInheritanceEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"inherit-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"inherit-user-{Guid.CreateVersion7():N}";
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
    public async Task Get_SeveralLevels_ShouldAnswerOwnFieldsAndTheBasesNearestFirst()
    {
        // Arrange
        var party = await CreateAsync("Party", null, Field("Code", "String"));
        var contact = await CreateAsync("Contact", party.Id, Field("Email", "String"));
        var person = await CreateAsync("Person", contact.Id, Field("Born", "DateTime"));

        // Act
        var read = await GetAsync(person.Id);

        // Assert
        read.Fields.Single().SchemaName.ShouldBe("born");
        read.Bases.Select(IdOf).ShouldBe([contact.Id, party.Id]);
        read.Bases[0].Fields.Single().SchemaName.ShouldBe("email");
        read.BasesIncomplete.ShouldBeFalse();
    }

    [Test]
    public async Task Get_Base_ShouldListEveryDerivedEntity()
    {
        // Arrange
        var party = await CreateAsync("Party", null);
        var contact = await CreateAsync("Contact", party.Id);
        var person = await CreateAsync("Person", contact.Id);

        // Act
        var read = await GetAsync(party.Id);

        // Assert
        read.Derived.Select(DerivedIdOf).ShouldBe([contact.Id, person.Id]);
        read.Derived.Select(DerivedBaseIdOf).ShouldBe([read.Id, contact.Id]);
        read.Bases.ShouldBeEmpty();
    }

    [Test]
    public async Task Get_Base_ShouldListTheRelationshipNamesOfADerivedEntity()
    {
        // Arrange
        var company = await CreateAsync("Company", null);
        var contact = await CreateAsync("Contact", null);
        var person = await CreateAsync("Person", contact.Id);
        (await _client.SafeAddEntityReferenceAsync(person.Id, Reference(company.Id, "ManyToOne")))
            .IsSuccess.ShouldBeTrue();

        // Act
        var read = await GetAsync(contact.Id);

        // Assert
        var side = (await GetAsync(person.Id)).References.Single();
        var listed = read.Derived.Single().References.Single();
        listed.SchemaName.ShouldBe(side.SchemaName);
        listed.Name.ShouldBe(side.Name);
    }

    [Test]
    public async Task AddReference_ShouldDescribeTheRelationshipsOfTheBase()
    {
        // Arrange
        var company = await CreateAsync("Company", null);
        var contact = await CreateAsync("Contact", null);
        var person = await CreateAsync("Person", contact.Id);
        (await _client.SafeAddEntityReferenceAsync(contact.Id, Reference(company.Id, "ManyToOne")))
            .IsSuccess.ShouldBeTrue();

        // Act
        var added = await _client.SafeAddEntityReferenceAsync(person.Id, Reference(company.Id, "ManyToOne"));

        // Assert
        var inherited = added.Value.Bases.Single().References.Single();
        inherited.Id.ShouldNotBe(Guid.Empty);
        inherited.RelatedEntityDisplayName.ShouldBe(company.DisplayName);
        added.Value.References.Count.ShouldBe(1);
    }

    [TestCase("", "Email")]
    [TestCase("email", "Mail")]
    public async Task Create_WithAnInheritedName_ShouldBeRefused(string schemaName, string displayName)
    {
        // Arrange
        var contact = await CreateAsync("Contact", null, Field("Email", "String"));
        var request = NewCreateDto(
            extendsEntityId: contact.Id, fields: [Field(displayName, "String", schemaName)]);

        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        AssertRefusedAt(result, "fields[0].schemaName",
            $"\"{contact.DisplayName}\" already has a field with the schema name \"email\".");
    }

    [Test]
    public async Task Update_WithAnInheritedName_ShouldBeRefused()
    {
        // Arrange
        var party = await CreateAsync("Party", null, Field("Code", "String"));
        var contact = await CreateAsync("Contact", party.Id);
        var person = await CreateAsync("Person", contact.Id);

        // Act
        var result = await UpdateAsync(person, Field("Name", "String"), Field("Code", "String"));

        // Assert
        AssertRefusedAt(result, "fields[1].schemaName",
            $"\"{party.DisplayName}\" already has a field with the schema name \"code\".");
    }

    [Test]
    public async Task Update_WithANameOfADerivedEntity_ShouldNameThatEntity()
    {
        // Arrange
        var party = await CreateAsync("Party", null);
        var contact = await CreateAsync("Contact", party.Id);
        var person = await CreateAsync("Person", contact.Id, Field("Email", "String"));

        // Act
        var result = await UpdateAsync(party, Field("Email", "String"));

        // Assert
        AssertRefusedAt(result, "fields[0].schemaName",
            $"\"{person.DisplayName}\", which is based on this entity, already has a field with the schema name \"email\".");
    }

    [Test]
    public async Task Update_OfABaseAndADerivedEntityAtOnce_ShouldGiveTheNameToOneOfThem()
    {
        // Arrange
        var contact = await CreateAsync("Contact", null);
        var person = await CreateAsync("Person", contact.Id);

        // Act
        var results = await Task.WhenAll(
            UpdateAsync(contact, Field("Email", "String")),
            UpdateAsync(person, Field("Email", "String")));

        // Assert
        results.Count(IsSaved).ShouldBe(1);
        var refused = results.Single(result => IsSaved(result) == false);
        AssertFailed(refused, 400);
        var errors = (JsonElement)refused.Errors.OfType<ApiError>().Single().Extensions!["errors"]!;
        var message = errors.GetProperty("fields[0].schemaName")[0].GetString();
        message.ShouldNotBeNull().ShouldEndWith("already has a field with the schema name \"email\".");
    }

    [Test]
    public async Task Create_WithRetiredAncestorFieldName_ShouldBeRefused()
    {
        // Arrange
        var party = await CreateAsync("Party", null, Field("Legacy Code", "String"));
        var updatedParty = await UpdateAsync(party);
        updatedParty.IsSuccess.ShouldBeTrue();
        var contact = await CreateAsync("Contact", party.Id);
        var request = NewCreateDto(
            extendsEntityId: contact.Id, fields: [Field("Legacy Code", "String")]);

        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        AssertRefusedAt(result, "fields[0].schemaName",
            $"\"{party.DisplayName}\" already used and removed a field with the schema name \"legacyCode\".");
    }

    [Test]
    public async Task Update_WithRetiredDescendantFieldName_ShouldBeRefused()
    {
        // Arrange
        var party = await CreateAsync("Party", null);
        var contact = await CreateAsync("Contact", party.Id);
        var person = await CreateAsync("Person", contact.Id, Field("Old Note", "String"));
        var updatedPerson = await UpdateAsync(person);
        updatedPerson.IsSuccess.ShouldBeTrue();

        // Act
        var result = await UpdateAsync(party, Field("Old Note", "String"));

        // Assert
        AssertRefusedAt(result, "fields[0].schemaName",
            $"\"{person.DisplayName}\", which is based on this entity, already used and removed a field with the schema name \"oldNote\".");
    }

    [Test]
    public async Task MissingBase_ShouldBeReportedAndStillAllowSaving()
    {
        // Arrange
        var person = await CreateAsync("Person", null);
        await PointAtMissingBaseAsync(person.Id);

        // Act
        var saved = await UpdateAsync(person, Field("Email", "String"));

        // Assert
        saved.IsSuccess.ShouldBeTrue();
        saved.Value.BasesIncomplete.ShouldBeTrue();
        (await GetAsync(person.Id)).BasesIncomplete.ShouldBeTrue();
    }

    private async Task<EntityDefinitionDto> CreateAsync(
        string prefix, Guid? basedOn, params FieldDefinitionDto[] fields)
    {
        var request = NewCreateDto(
            displayName: $"{prefix} {Guid.CreateVersion7():N}", extendsEntityId: basedOn, fields: [.. fields]);
        var created = await _client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value;
    }

    private async Task<EntityDefinitionDto> GetAsync(Guid id)
    {
        var read = await _client.SafeGetEntityDefinitionAsync(id);
        read.IsSuccess.ShouldBeTrue();
        return read.Value;
    }

    private Task<Result<EntityDefinitionDto>> UpdateAsync(
        EntityDefinitionDto entity, params FieldDefinitionDto[] fields) =>
        _client.SafeUpdateEntityDefinitionAsync(entity.Id, Update(entity.ETag, fields: [.. fields]));

    // Written straight to storage: the API refuses a base that does not exist.
    private Task PointAtMissingBaseAsync(Guid id) =>
        EntityDefinitionStorageEdits.SetBaseAsync(_factory, _tenantId, id, Guid.CreateVersion7());

    private static Guid IdOf(BaseEntityDto entity) => entity.EntityId;

    private static Guid DerivedIdOf(DerivedEntityDto entity) => entity.EntityId;

    private static Guid? DerivedBaseIdOf(DerivedEntityDto entity) => entity.BasedOnEntityId;

    private static bool IsSaved(Result<EntityDefinitionDto> result) => result.IsSuccess;

    private static void AssertRefusedAt(ResultBase result, string key, string message)
    {
        AssertFailed(result, 400);
        var errors = (JsonElement)result.Errors.OfType<ApiError>().Single().Extensions!["errors"]!;
        errors.GetProperty(key)[0].GetString().ShouldBe(message);
    }
}