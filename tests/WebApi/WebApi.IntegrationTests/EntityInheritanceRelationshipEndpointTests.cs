using System.Text.Json;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.Results.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using FluentResults;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>A relationship cannot newly take a name that a base, or an entity based on this one, has.</summary>
[TestFixture]
public class EntityInheritanceRelationshipEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"chain-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"chain-user-{Guid.CreateVersion7():N}";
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
    public async Task Add_WithANameOfABase_ShouldBeRefused()
    {
        // Arrange
        var (contact, person, company) = await CreateFamilyAsync();
        await AddAsync(contact.Id, Named(company.Id, "Employer", "Staff"));

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(person.Id, Named(company.Id, " employer", "People"));

        // Assert
        AssertRefused(result, 409, ProblemDetailsConstants.RelationshipNameTaken,
            $"\"{contact.DisplayName}\" already has a relationship called \"Employer\".");
    }

    [Test]
    public async Task Add_WithANameOfADerivedEntity_ShouldNameThatEntity()
    {
        // Arrange
        var (contact, person, company) = await CreateFamilyAsync();
        await AddAsync(person.Id, Named(company.Id, "Employer", "Staff"));

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(contact.Id, Named(company.Id, "Employer", "People"));

        // Assert
        AssertRefused(result, 409, ProblemDetailsConstants.RelationshipNameTaken,
            $"\"{person.DisplayName}\", which is based on this entity, already has a relationship called \"Employer\".");
    }

    [Test]
    public async Task Add_WithAReverseNameOfABaseOfTheTarget_ShouldSayItIsTheRelatedSide()
    {
        // Arrange
        var (contact, person, company) = await CreateFamilyAsync();
        await AddAsync(contact.Id, Named(company.Id, "Employer", "Staff"));
        var order = await CreateAsync("Order", null);

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(order.Id, Named(person.Id, "Buyer", "Employer"));

        // Assert
        AssertRefused(result, 409, ProblemDetailsConstants.RelatedRelationshipNameTaken,
            $"\"{contact.DisplayName}\" already has a relationship called \"Employer\".");
    }

    [TestCase("employer", null, "schemaName", "ManyToOne", "employerId")]
    [TestCase(null, "employer", "reverseSchemaName", "OneToMany", "employerIds")]
    public async Task Add_WithATakenSchemaName_ShouldBeRefusedAtIt(
        string? schemaName, string? reverse, string key, string heldType, string held)
    {
        // Arrange
        var (contact, person, company) = await CreateFamilyAsync();
        var existing = Named(company.Id, "Employer", "Staff", "employer");
        existing.ReferenceType = heldType;
        await AddAsync(contact.Id, existing);
        var other = await CreateAsync("Order", null);
        var (source, target) = key == "schemaName" ? (person, other) : (other, person);

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(
            source.Id, Named(target.Id, "Buyer", "Orders", schemaName, reverse));

        // Assert
        AssertRefusedAt(result, key,
            $"\"{contact.DisplayName}\" already has a relationship with the schema name \"{held}\".");
    }

    [Test]
    public async Task Add_WithBlankNames_ShouldNumberAroundTheTakenOnes()
    {
        // Arrange
        var (contact, person, company) = await CreateFamilyAsync();
        var inherited = await AddAsync(contact.Id, Reference(company.Id, "ManyToOne"));

        // Act
        var added = await AddAsync(person.Id, Reference(company.Id, "ManyToOne"));

        // Assert
        var side = added.References.Single();
        side.Name.ShouldBe($"{company.DisplayName} 2");
        side.SchemaName.ShouldNotBe(inherited.References.Single().SchemaName);
    }

    [Test]
    public async Task Add_BetweenABaseAndItsDerivedEntity_ShouldNotGiveBothSidesOneName()
    {
        // Arrange
        var (contact, person, _) = await CreateFamilyAsync();

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(contact.Id, Named(person.Id, "Mentor", "Mentor"));

        // Assert
        AssertRefused(result, 409, ProblemDetailsConstants.RelatedRelationshipNameTaken,
            $"\"{contact.DisplayName}\" already has a relationship called \"Mentor\".");
        (await GetAsync(person.Id)).References.ShouldBeEmpty();
    }

    [Test]
    public async Task Create_WithANameOfABase_ShouldBeRefusedAtTheReference()
    {
        // Arrange
        var (contact, _, company) = await CreateFamilyAsync();
        await AddAsync(contact.Id, Named(company.Id, "Employer", "Staff"));
        var request = NewCreateDto(extendsEntityId: contact.Id);
        request.References = [Named(company.Id, "Employer", "People")];

        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        AssertRefusedAt(result, "references[0]",
            $"\"{contact.DisplayName}\" already has a relationship called \"Employer\".", 409);
    }

    [Test]
    public async Task Create_WithOneReverseNameOnABaseAndItsDerivedEntity_ShouldBeRefused()
    {
        // Arrange
        var (contact, person, _) = await CreateFamilyAsync();
        var request = NewCreateDto();
        request.References = [Named(contact.Id, "First", "Orders"), Named(person.Id, "Second", "Orders")];

        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        AssertRefusedAt(result, "references[1]",
            $"\"{contact.DisplayName}\" already has a relationship called \"Orders\".", 409);
        (await GetAsync(contact.Id)).References.ShouldBeEmpty();
    }

    [TestCase("Boss", "People", ProblemDetailsConstants.RelationshipNameTaken)]
    [TestCase("Workplace", "Members", ProblemDetailsConstants.RelatedRelationshipNameTaken)]
    public async Task Edit_WithANewTakenName_ShouldBeRefused(string name, string reverseName, string code)
    {
        // Arrange
        var (contact, person, company) = await CreateFamilyAsync();
        var vendor = await CreateAsync("Vendor", company.Id);
        await AddAsync(contact.Id, Named(company.Id, "Boss", "Staff"));
        await AddAsync(company.Id, Named(person.Id, "Members", "Club"));
        var side = await AddAsync(person.Id, Named(vendor.Id, "Workplace", "People", "workplace"));

        // Act
        var result = await UpdateAsync(person.Id, "workplaceId", side.ETag, name, reverseName);

        // Assert
        AssertRefused(result, 409, code);
    }

    [Test]
    public async Task Edit_WithAnUnchangedNameThatClashes_ShouldStaySaveable()
    {
        // Arrange
        var company = await CreateAsync("Company", null);
        var contact = await CreateAsync("Contact", null);
        await AddAsync(contact.Id, Named(company.Id, "Employer", "Staff"));
        var person = await CreateAsync("Person", null);
        var side = await AddAsync(person.Id, Named(company.Id, "Employer", "People", "employer"));
        await BaseOnAsync(person.Id, contact.Id);

        // Act
        var result = await UpdateAsync(person.Id, "employerId", side.ETag, "Employer", "Workers");

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private async Task<(EntityDefinitionDto Contact, EntityDefinitionDto Person, EntityDefinitionDto Company)>
        CreateFamilyAsync()
    {
        var contact = await CreateAsync("Contact", null);
        var person = await CreateAsync("Person", contact.Id);
        return (contact, person, await CreateAsync("Company", null));
    }

    private async Task<EntityDefinitionDto> CreateAsync(string prefix, Guid? basedOn)
    {
        var request = NewCreateDto(
            displayName: $"{prefix} {Guid.CreateVersion7():N}", extendsEntityId: basedOn);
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

    private async Task<EntityDefinitionDto> AddAsync(Guid id, CreateEntityReferenceDto request)
    {
        var added = await _client.SafeAddEntityReferenceAsync(id, request);
        added.IsSuccess.ShouldBeTrue();
        return added.Value;
    }

    private Task<Result<EntityDefinitionDto>> UpdateAsync(
        Guid id, string schemaName, long eTag, string name, string reverseName) =>
        _client.SafeUpdateEntityReferenceAsync(
            id, schemaName, new UpdateEntityReferenceDto { ETag = eTag, Name = name, ReverseName = reverseName });

    // Written straight to storage: the API never changes the base of an entity.
    private Task BaseOnAsync(Guid id, Guid baseId) =>
        EntityDefinitionStorageEdits.SetBaseAsync(_factory, _tenantId, id, baseId);

    private static CreateEntityReferenceDto Named(
        Guid relatedId, string name, string reverseName, string? schemaName = null, string? reverseSchemaName = null)
    {
        var request = Reference(relatedId, "ManyToOne", schemaName);
        request.Name = name;
        request.ReverseName = reverseName;
        request.ReverseSchemaName = reverseSchemaName;
        return request;
    }

    private static void AssertRefused(ResultBase result, int statusCode, string code, string? message = null)
    {
        var error = result.Errors.OfType<ApiError>().Single();
        error.StatusCode.ShouldBe(statusCode);
        error.ReportedCode.ShouldBe(code);
        if (message is { })
        {
            error.Message.ShouldBe(message);
        }
    }

    private static void AssertRefusedAt(ResultBase result, string key, string message, int statusCode = 400)
    {
        var error = result.Errors.OfType<ApiError>().Single();
        error.StatusCode.ShouldBe(statusCode);
        var errors = (JsonElement)error.Extensions!["errors"]!;
        errors.GetProperty(key)[0].GetString().ShouldBe(message);
    }
}