using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.Blueprints.Domain;
using Dilcore.Results.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using FluentResults;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointFields;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class EntityDefinitionEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"bp-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"bp-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = _tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
    }

    [SetUp]
    public void SetUp()
    {
        _factory.FakeUser.IsAuthenticated = true;
        var typedClient = _factory.CreateTypedClient<IBlueprintsClient>(_tenantId);
        _disposableClient = typedClient;
        _client = typedClient.Client;
    }

    [TearDown]
    public void TearDown()
    {
        _disposableClient.Dispose();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        await _factory.DisposeAsync();
    }

    #region POST /blueprints/entity-definitions

    [Test]
    public async Task Create_ShouldReturn201_WhenValid()
    {
        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(NewCreateDto(displayName: "Customer Profile"));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        AssertCreatedCustomerProfile(result.Value);
    }

    [Test]
    public async Task Create_ShouldReturnFields_WhenProvided()
    {
        // Act
        var created = await CreateEntityAsync(NewCreateDto(fields: NestedAddressFields()));

        // Assert
        AssertNestedAddressFields(created);
    }

    [Test]
    public async Task Create_ShouldReturn201_WithCustomFieldSchemaNames()
    {
        // Act
        var created = await CreateEntityAsync(NewCreateDto(fields:
        [
            Field("User Phone", "String", schemaName: "phone-number")
        ]));

        // Assert
        created.Fields.Count.ShouldBe(1);
        created.Fields[0].SchemaName.ShouldBe("phoneNumber", "Hyphenated schema name should be camelCased");
        created.Fields[0].DisplayName.ShouldBe("User Phone");
    }

    [TestCase("orderItem", "orderItem")]
    [TestCase("shipItem", "shipitem")]
    public async Task Create_ShouldReturn409WithItsOwnCode_WhenSchemaNameTaken(string first, string second)
    {
        // Arrange
        await CreateWithSchemaNameAsync(first);

        // Act
        var taken = await CreateWithSchemaNameAsync(second);

        // Assert
        var error = taken.Errors.OfType<ApiError>().Single();
        error.StatusCode.ShouldBe(409);
        error.ReportedCode.ShouldBe(ProblemDetailsConstants.EntitySchemaNameTaken);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenDisplayNameEmpty()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(displayName: ""), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenDisplayNameTooLong()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(displayName: new string('a', 129)), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenDisplayNameHasNoAlphanumeric()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(displayName: "!!!"), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenDescriptionTooLong()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(description: new string('a', 201)), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenFieldTypeInvalid()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields: [Field("Bad", "Invalid")]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn201_WhenExtendsExistingEntity()
    {
        // Arrange
        var parent = await CreateEntityAsync(NewCreateDto(displayName: $"ParentEntity {Guid.CreateVersion7():N}"));

        // Act
        var child = await CreateEntityAsync(new CreateEntityDefinitionDto
        {
            DisplayName = $"ChildEntity {Guid.CreateVersion7():N}",
            Description = "Extends parent",
            ExtendsEntityId = parent.Id
        });

        // Assert
        child.ExtendsEntityId.ShouldBe(parent.Id);
    }

    [Test]
    public async Task Create_ShouldFail_WhenExtendsNonExistentEntity()
    {
        // Act & Assert
        await AssertCreateFailedAsync(new CreateEntityDefinitionDto
        {
            DisplayName = $"Orphan {Guid.CreateVersion7():N}",
            Description = "References nothing",
            ExtendsEntityId = Guid.CreateVersion7()
        }, 400);
    }

    [Test]
    public async Task Create_ShouldReturn401_WhenNotAuthenticated()
    {
        // Arrange
        _factory.FakeUser.IsAuthenticated = false;

        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(), 401);
    }

    [Test]
    public async Task Create_ShouldReturn409_WhenDuplicateDisplayName()
    {
        // Arrange
        var displayName = $"Unique Entity {Guid.CreateVersion7():N}";
        await CreateEntityAsync(NewCreateDto(displayName: displayName));

        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(displayName: displayName), 409);
    }

    [Test]
    public async Task Create_ShouldReturn409_WhenExplicitSchemaNameAlreadyExists()
    {
        // Arrange
        var schemaName = $"customSchema{Guid.CreateVersion7():N}";
        await CreateEntityAsync(NewCreateDto(schemaName: schemaName));

        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(schemaName: schemaName), 409);
    }

    [Test]
    public async Task Create_ShouldReturn201_WithCustomEntitySchemaName()
    {
        // Arrange
        var schemaName = $"my-entity-{Guid.CreateVersion7().ToString("N")}";

        // Act
        var created = await CreateEntityAsync(NewCreateDto(displayName: "Test Entity", schemaName: schemaName));

        // Assert
        created.SchemaName.ShouldBe(SchemaNameGenerator.Generate(schemaName), "Hyphenated schema name should be camelCased");
    }

    [Test]
    public async Task Create_ShouldReturn201_WithCustomSchemaName()
    {
        // Arrange
        var request = NewCreateDto(schemaName: $"my-custom-schema-{Guid.CreateVersion7().ToString("N")}");

        // Act
        var created = await CreateEntityAsync(request);

        // Assert
        created.SchemaName.ShouldStartWith("myCustomSchema");
        created.SchemaName.ShouldNotBe(
            SchemaNameGenerator.Generate(request.DisplayName),
            "Schema name should derive from the explicit SchemaName, not DisplayName");
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenObjectFieldHasNoNestedFields()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields: [Field("Details", "Object")]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenArrayFieldHasNoNestedFields()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields: [Field("Items", "Array")]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenPrimitiveFieldHasNestedFields()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields:
        [
            Field("Name", "String", fields: [Field("Sub", "String")])
        ]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenNestingDepthExceeded()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields: [NestedBeyondMaxDepth()]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenTooManyTopLevelFields()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields: TooManyTopLevelFields()), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenTooManyNestedFields()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields: TooManyNestedFields()), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenFieldSchemaNameIsReserved()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields: [Field("Id", "String")]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenDuplicateFieldSchemaNames()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(fields:
        [
            Field("Full Name", "String"),
            Field("Full Name", "Number")
        ]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn201_WithAllPrimitiveFieldTypes()
    {
        // Act
        var created = await CreateEntityAsync(NewCreateDto(fields: PrimitiveFields()));

        // Assert
        created.Fields.Count.ShouldBe(6);
        created.Fields.Select(GetFieldType).ShouldBe(["String", "Number", "Boolean", "DateTime", "File", "Identifier"]);
    }

    [Test]
    public async Task Create_ShouldReturn201_WithArrayFieldType()
    {
        // Act
        var created = await CreateEntityAsync(NewCreateDto(fields: [ArrayTagsField()]));

        // Assert
        created.Fields.Count.ShouldBe(1);
        created.Fields[0].Type.ShouldBe("Array");
        created.Fields[0].SchemaName.ShouldBe("tagsList");
        created.Fields[0].Fields.ShouldNotBeNull();
        created.Fields[0].Fields!.Count.ShouldBe(1);
    }

    [Test]
    public async Task Create_ShouldReturn201_WithDeeplyNestedComplexFields()
    {
        // Act
        var created = await CreateEntityAsync(NewCreateDto(fields: [DeepRootField()]));

        // Assert
        AssertDeeplyNestedFields(created);
    }

    [Test]
    public async Task Create_ShouldReturn201_WithIsAbstractTrue()
    {
        // Act
        var created = await CreateEntityAsync(NewCreateDto(
            displayName: $"Abstract Entity {Guid.CreateVersion7():N}",
            isAbstract: true));

        // Assert
        created.IsAbstract.ShouldBeTrue();
    }

    [Test]
    public async Task Create_ShouldReturn201_WithTags()
    {
        // Act
        var created = await CreateEntityAsync(NewCreateDto(tags: ["crm", "billing", "v2"]));

        // Assert
        created.Tags.Count.ShouldBe(3);
        created.Tags.ShouldContain("crm");
        created.Tags.ShouldContain("billing");
        created.Tags.ShouldContain("v2");
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenTooManyTags()
    {
        // Act
        var tags = Enumerable.Range(0, 21).Select(FormatTag).ToList();

        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(tags: tags), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenTagTooLong()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(tags: [new string('a', 65)]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenTagHasInvalidFormat()
    {
        // Act & Assert
        await AssertCreateFailedAsync(NewCreateDto(tags: ["invalid tag with spaces"]), 400);
    }

    [Test]
    public async Task Create_ShouldReturn201_WithReferences()
    {
        // Arrange
        var target = await CreateEntityAsync(NewCreateDto(displayName: $"Target {Guid.CreateVersion7():N}"));
        var request = NewCreateDto(displayName: $"Source {Guid.CreateVersion7():N}");
        request.References = [Reference(target.Id, "OneToMany", "myTarget")];

        // Act
        var created = await CreateEntityAsync(request);

        // Assert
        AssertReference(created, "myTargetIds", "OneToMany", target.Id);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenReferenceTargetNotExists()
    {
        // Arrange
        var request = NewCreateDto(displayName: $"Source {Guid.CreateVersion7():N}");
        request.References = [Reference(Guid.CreateVersion7(), "OneToMany")];

        // Act & Assert
        await AssertCreateFailedAsync(request, 400);
    }

    [Test]
    public async Task Create_ShouldReturn400_WhenReferenceValidationFails()
    {
        // Arrange
        var request = NewCreateDto(displayName: $"Source {Guid.CreateVersion7():N}");
        request.References = [Reference(Guid.CreateVersion7(), "InvalidType")];

        // Act & Assert
        await AssertCreateFailedAsync(request, 400);
    }

    #endregion

    #region GET /blueprints/entity-definitions

    [Test]
    public async Task GetList_ShouldReturnPagedList()
    {
        // Arrange
        await CreateEntityAsync(NewCreateDto());
        await CreateEntityAsync(NewCreateDto());

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBeGreaterThanOrEqualTo(2);
        result.Value.TotalCount.ShouldBeGreaterThanOrEqualTo(2);
    }

    [Test]
    public async Task GetList_ShouldReturn401_WhenNotAuthenticated()
    {
        // Arrange
        _factory.FakeUser.IsAuthenticated = false;

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync();

        // Assert
        AssertFailed(result, 401);
    }

    [Test]
    public async Task GetList_ShouldRespectPagination()
    {
        // Arrange
        var tag = $"page-{Guid.CreateVersion7():N}";
        await CreateTaggedEntitiesAsync(tag, 3);

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync(skip: 0, take: 2, tags: tag);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBe(2);
        result.Value.TotalCount.ShouldBeGreaterThanOrEqualTo(3);
    }

    [Test]
    public async Task GetList_ShouldReturnEmpty_WhenSkipBeyondData()
    {
        // Arrange
        var tag = $"skiptest-{Guid.CreateVersion7():N}";

        await CreateEntityAsync(NewCreateDto(tags: [tag]));

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync(skip: 1000, take: 10, tags: tag);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBe(0);
        result.Value.TotalCount.ShouldBeGreaterThanOrEqualTo(1);
    }

    [Test]
    public async Task GetList_ShouldFilterBySearch()
    {
        // Arrange
        var marker = $"SearchTarget{Guid.CreateVersion7():N}";

        await CreateEntityAsync(NewCreateDto(displayName: marker));
        await CreateEntityAsync(NewCreateDto(displayName: "Unrelated Entity zz"));

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync(search: marker);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBeGreaterThanOrEqualTo(1);
        result.Value.Items.ShouldAllBe(e => e.DisplayName.Contains(marker));
    }

    [Test]
    public async Task GetList_ShouldFilterByIsAbstract()
    {
        // Arrange
        var tag = $"abstract-filter-{Guid.CreateVersion7():N}";

        await CreateEntityAsync(NewCreateDto(isAbstract: true, tags: [tag]));
        await CreateEntityAsync(NewCreateDto(isAbstract: false, tags: [tag]));

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync(isAbstract: true, tags: tag);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldAllBe(e => e.IsAbstract);
        result.Value.Items.Count.ShouldBeGreaterThanOrEqualTo(1);
    }

    [Test]
    public async Task GetList_ShouldFilterByTags()
    {
        // Arrange
        var uniqueTag = $"tagfilter-{Guid.CreateVersion7():N}";

        await CreateEntityAsync(NewCreateDto(tags: [uniqueTag, "common"]));
        await CreateEntityAsync(NewCreateDto(tags: ["other"]));

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync(tags: uniqueTag);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBeGreaterThanOrEqualTo(1);
        result.Value.Items.ShouldAllBe(e => e.Tags.Contains(uniqueTag));
    }

    [Test]
    public async Task GetList_ShouldReturnEmpty_WhenNoMatch()
    {
        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync(search: $"NonExistent{Guid.CreateVersion7():N}");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBe(0);
        result.Value.TotalCount.ShouldBe(0);
    }

    #endregion

    #region GET /blueprints/entity-definitions/{id}

    [Test]
    public async Task GetById_ShouldReturnEntity_WhenExists()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto(displayName: "GetById Target"));

        // Act
        var result = await _client.SafeGetEntityDefinitionAsync(created.Id);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(created.Id);
        result.Value.DisplayName.ShouldBe("GetById Target");
    }

    [Test]
    public async Task GetById_ShouldReturn404_WhenNotExists()
    {
        // Act
        var result = await _client.SafeGetEntityDefinitionAsync(Guid.CreateVersion7());

        // Assert
        AssertFailed(result, 404);
    }

    #endregion

    #region PUT /blueprints/entity-definitions/{id}

    [Test]
    public async Task Update_ShouldReturnUpdated_WhenValid()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto(displayName: "Before Update"));

        // Act
        var result = await _client.SafeUpdateEntityDefinitionAsync(created.Id, CreateValidUpdateDto(created.ETag));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        AssertUpdatedEntity(result.Value, created.Id);
    }

    [Test]
    public async Task Update_ShouldReturn409_WhenETagMismatch()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act
        var result = await _client.SafeUpdateEntityDefinitionAsync(
            created.Id,
            Update(created.ETag + 999, description: "Should not apply"));

        // Assert
        AssertFailed(result, 409);
    }

    [Test]
    public async Task Update_ShouldReturn404_WhenNotExists()
    {
        // Act
        var result = await _client.SafeUpdateEntityDefinitionAsync(
            Guid.CreateVersion7(),
            Update(1, description: "Nonexistent"));

        // Assert
        AssertFailed(result, 404);
    }

    [Test]
    public async Task Update_ShouldReturn400_WhenDescriptionTooLong()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act & Assert
        await AssertUpdateFailedAsync(created.Id, Update(created.ETag, description: new string('a', 201)), 400);
    }

    [Test]
    public async Task Update_ShouldPreserveExistingFieldSchemaNames()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto(fields: [Field("Email Address", "String")]));

        // Act
        var updated = await UpdateEntityAsync(created.Id, Update(created.ETag, fields:
        [
            Field("Email Address Renamed", "String", schemaName: "emailAddress"),
            Field("Phone Number", "String")
        ]));

        // Assert
        updated.Fields.Count.ShouldBe(2);
        updated.Fields[0].SchemaName.ShouldBe("emailAddress");
        updated.Fields[1].SchemaName.ShouldBe("phoneNumber");
    }

    [Test]
    public async Task Update_ShouldRemoveFields_WhenOmittedFromUpdate()
    {
        // Arrange
        var created = await CreateTwoFieldEntityAsync();

        // Act
        var updated = await UpdateEntityAsync(created.Id, Update(created.ETag, fields:
        [
            Field("Keep Me", "String", schemaName: "keepMe")
        ]));

        // Assert
        AssertKeptFieldOnly(updated);
    }

    [Test]
    public async Task Update_ShouldReturn400_WhenReservedFieldName()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act & Assert
        await AssertUpdateFailedAsync(created.Id, Update(created.ETag, fields: [Field("Type", "String")]), 400);
    }

    [Test]
    public async Task Update_ShouldReturn400_WhenDuplicateFieldNames()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act & Assert
        await AssertUpdateFailedAsync(created.Id, Update(created.ETag, fields:
        [
            Field("Status", "String"),
            Field("Status", "Number")
        ]), 400);
    }

    [Test]
    public async Task Update_ShouldReturn400_WhenObjectFieldHasNoNestedFields()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act & Assert
        await AssertUpdateFailedAsync(created.Id, Update(created.ETag, fields: [Field("Details", "Object")]), 400);
    }

    [Test]
    public async Task Update_ShouldReturn400_WhenDisplayNameTooLong()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act & Assert
        await AssertUpdateFailedAsync(created.Id, Update(created.ETag, displayName: new string('a', 129)), 400);
    }

    [Test]
    public async Task Update_ShouldReturn400_WhenDisplayNameHasNoAlphanumeric()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act & Assert
        await AssertUpdateFailedAsync(created.Id, Update(created.ETag, displayName: "!!!"), 400);
    }

    [Test]
    public async Task Update_ShouldReturn400_WhenFieldTypeInvalid()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act & Assert
        await AssertUpdateFailedAsync(created.Id, Update(created.ETag, fields: [Field("Bad Field", "Invalid")]), 400);
    }

    [Test]
    public async Task Update_ShouldSupportSequentialETagChaining()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto());

        // Act
        var first = await UpdateEntityAsync(created.Id, Update(created.ETag, description: "First update"));

        first.ETag.ShouldNotBe(created.ETag);

        var second = await UpdateEntityAsync(created.Id, Update(first.ETag, description: "Second update"));

        // Assert
        second.Description.ShouldBe("Second update");
        second.ETag.ShouldNotBe(first.ETag);
    }

    [Test]
    public async Task Update_ShouldNotChangeSchemaName_WhenDisplayNameChanges()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto(displayName: "Original Name For Schema"));

        // Act
        var updated = await UpdateEntityAsync(created.Id, Update(created.ETag, displayName: "Completely Different Name"));

        // Assert
        updated.DisplayName.ShouldBe("Completely Different Name");
        updated.SchemaName.ShouldBe(created.SchemaName);
    }

    #endregion

    #region DELETE /blueprints/entity-definitions/{id}

    [Test]
    public async Task Delete_ShouldReturn200_WhenExists()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto(displayName: "To Delete"));

        // Act
        var result = await _client.SafeDeleteEntityDefinitionAsync(created.Id);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task Delete_ShouldReturn404_WhenNotExists()
    {
        // Act
        var result = await _client.SafeDeleteEntityDefinitionAsync(Guid.CreateVersion7());

        // Assert
        AssertFailed(result, 404);
    }

    [Test]
    public async Task Delete_ThenGet_ShouldReturn404()
    {
        // Arrange
        var created = await CreateEntityAsync(NewCreateDto(displayName: "Ephemeral"));

        // Act
        (await _client.SafeDeleteEntityDefinitionAsync(created.Id)).IsSuccess.ShouldBeTrue();

        // Assert
        AssertFailed(await _client.SafeGetEntityDefinitionAsync(created.Id), 404);
    }

    [Test]
    public async Task Delete_ThenGetList_ShouldNotContainDeletedEntity()
    {
        // Arrange
        var tag = $"dellist-{Guid.CreateVersion7():N}";

        var created = await CreateEntityAsync(NewCreateDto(tags: [tag]));

        (await _client.SafeDeleteEntityDefinitionAsync(created.Id)).IsSuccess.ShouldBeTrue();

        // Act
        var result = await _client.SafeGetEntityDefinitionsAsync(tags: tag);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldNotContain(e => e.Id == created.Id);
    }

    [Test]
    public async Task Delete_ThenCreateWithSameName_ShouldSucceed()
    {
        // Arrange
        var displayName = $"Recyclable {Guid.CreateVersion7():N}";
        var created = await CreateEntityAsync(NewCreateDto(displayName: displayName));
        (await _client.SafeDeleteEntityDefinitionAsync(created.Id)).IsSuccess.ShouldBeTrue();

        // Act
        var result = await CreateEntityAsync(NewCreateDto(displayName: displayName));

        // Assert
        result.DisplayName.ShouldBe(displayName);
    }

    #endregion

    #region Lifecycle

    [Test]
    public async Task FullLifecycle_CreateGetUpdateGetDeleteGet()
    {
        // Arrange
        var created = await CreateLifecycleEntityAsync();

        // Act
        await AssertFetchedLifecycleEntityAsync(created);
        var updated = await UpdateLifecycleEntityAsync(created);
        await AssertRefetchedLifecycleEntityAsync(created.Id);
        await DeleteAndAssertMissingAsync(created.Id);

        // Assert
        updated.SchemaName.ShouldBe(created.SchemaName);
    }

    #endregion

    #region References

    [Test]
    public async Task AddReference_ShouldReturn201_WhenAddingReferenceToExistingEntity()
    {
        // Arrange
        var order = await CreateNamedAsync("Order");
        var customer = await CreateNamedAsync("Customer");

        // Act
        var added = await AddReferenceAsync(order.Id, Reference(customer.Id, "OneToMany"));

        // Assert
        added.References.Count.ShouldBe(1);
        added.References[0].ReferenceType.ShouldBe("OneToMany");
        added.References[0].RelatedEntityDefinitionId.ShouldBe(customer.Id);
        added.References[0].RelatedEntitySchemaName.ShouldBe(customer.SchemaName);
    }

    [Test]
    public async Task AddReference_ShouldReturn201_WhenSelfReference()
    {
        // Arrange
        var employee = await CreateNamedAsync("Employee");

        // Act
        var added = await AddReferenceAsync(employee.Id, Reference(employee.Id, "ManyToOne", "manager"));

        // Assert
        added.References.Count.ShouldBe(2);
        added.References.ShouldContain(r => r.SchemaName == "managerId");
        added.References.ShouldContain(r => r.SchemaName == $"{employee.SchemaName}Ids");
    }

    [Test]
    public async Task AddReference_ShouldReturn404_WhenEntityNotExists()
    {
        // Arrange
        var customer = await CreateEntityAsync(NewCreateDto(displayName: "Customer"));

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(
            Guid.CreateVersion7(),
            Reference(customer.Id, "OneToMany"));

        // Assert
        AssertFailed(result, 404);
    }

    [Test]
    public async Task AddReference_ShouldReturn404_WhenRelatedEntityNotExists()
    {
        // Arrange
        var order = await CreateEntityAsync(NewCreateDto(displayName: "Order"));

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(order.Id, Reference(Guid.CreateVersion7(), "OneToMany"));

        // Assert
        AssertFailed(result, 404);
    }

    [Test]
    public async Task RemoveReference_ShouldReturn200_WhenReferenceExists()
    {
        // Arrange
        var order = await CreateNamedAsync("Order");
        var customer = await CreateNamedAsync("Customer");

        // Act
        var added = await AddReferenceAsync(order.Id, Reference(customer.Id, "OneToMany"));

        var removeResult = await _client.SafeRemoveEntityReferenceAsync(order.Id, added.References[0].SchemaName);

        // Assert
        removeResult.IsSuccess.ShouldBeTrue();
        (await GetEntityAsync(order.Id)).References.ShouldBeEmpty();
    }

    [Test]
    public async Task RemoveReference_ShouldReturn404_WhenEntityNotExists()
    {
        // Act
        var result = await _client.SafeRemoveEntityReferenceAsync(Guid.CreateVersion7(), "customer");

        // Assert
        AssertFailed(result, 404);
    }

    [Test]
    public async Task RemoveReference_ShouldReturn404_WhenReferenceNotExists()
    {
        // Arrange
        var created = await CreateNamedAsync("Order");

        // Act
        var result = await _client.SafeRemoveEntityReferenceAsync(created.Id, "nonexistent");

        // Assert
        AssertFailed(result, 404);
    }

    [Test]
    public async Task RemoveReference_ShouldRemoveReverseReference_WhenCrossEntity()
    {
        // Arrange
        var order = await CreateNamedAsync("Order");
        var customer = await CreateNamedAsync("Customer");
        var added = await AddReferenceAsync(order.Id, Reference(customer.Id, "OneToMany"));

        // Act
        await _client.SafeRemoveEntityReferenceAsync(order.Id, added.References[0].SchemaName);

        // Assert
        (await GetEntityAsync(customer.Id)).References.ShouldBeEmpty();
    }

    [Test]
    public async Task RemoveReference_ShouldSucceed_WhenSelfReference()
    {
        // Arrange
        var employee = await CreateNamedAsync("Employee");

        // Act
        await AddReferenceAsync(employee.Id, Reference(employee.Id, "ManyToOne", "manager"));

        var removeResult = await _client.SafeRemoveEntityReferenceAsync(employee.Id, "managerId");

        // Assert
        removeResult.IsSuccess.ShouldBeTrue();
        (await GetEntityAsync(employee.Id)).References.ShouldBeEmpty();
    }

    [Test]
    public async Task Update_ShouldPreserveReferences_WhenUpdatingEntity()
    {
        // Arrange
        var order = await CreateNamedAsync("Order");
        var customer = await CreateNamedAsync("Customer");

        // Act
        var added = await AddReferenceAsync(order.Id, Reference(customer.Id, "OneToMany"));

        var updated = await UpdateEntityAsync(order.Id, Update(added.ETag, description: "Updated description"));

        // Assert
        updated.References.Count.ShouldBe(1);
        updated.Description.ShouldBe("Updated description");
    }

    [Test]
    public async Task GetById_ShouldReturnReferences_WhenEntityHasReferences()
    {
        // Arrange
        var order = await CreateNamedAsync("Order");
        var customer = await CreateNamedAsync("Customer");

        // Act
        await AddReferenceAsync(order.Id, Reference(customer.Id, "OneToMany"));

        var fetched = await GetEntityAsync(order.Id);

        // Assert
        fetched.References.Count.ShouldBe(1);
        fetched.References[0].RelatedEntityDefinitionId.ShouldBe(customer.Id);
    }

    #endregion

    #region Extends Entity

    [Test]
    public async Task Create_ShouldReturn201_WhenExtendsAbstractParent()
    {
        // Act
        var parent = await CreateEntityAsync(NewCreateDto(
            displayName: $"Abstract Parent {Guid.CreateVersion7():N}",
            isAbstract: true));
        var child = await CreateEntityAsync(NewCreateDto(
            displayName: $"Concrete Child {Guid.CreateVersion7():N}",
            extendsEntityId: parent.Id));

        // Assert
        child.ExtendsEntityId.ShouldBe(parent.Id);
        child.IsAbstract.ShouldBeFalse();
    }

    [Test]
    public async Task Delete_ShouldReturn409AndKeepTheParent_WhenAnEntityIsBasedOnIt()
    {
        // Arrange
        var parent = await CreateNamedAsync("Parent To Delete");
        var child = await CreateEntityAsync(NewCreateDto(
            displayName: $"Derived Child {Guid.CreateVersion7():N}",
            extendsEntityId: parent.Id));

        // Act
        var result = await _client.SafeDeleteEntityDefinitionAsync(parent.Id);

        // Assert
        AssertFailed(result, 409);
        (await _client.SafeGetEntityDefinitionAsync(parent.Id)).IsSuccess.ShouldBeTrue();
        (await _client.SafeGetEntityDefinitionAsync(child.Id)).Value.ExtendsEntityId.ShouldBe(parent.Id);
    }

    [Test]
    public async Task AddReference_ShouldReturn400_WhenReferenceLimitExceeded()
    {
        // Arrange
        var source = await CreateNamedAsync("Source");

        // Act
        await FillReferencesToLimitAsync(source.Id);
        var extraTarget = await CreateNamedAsync("Extra Target");

        var overLimitResult = await _client.SafeAddEntityReferenceAsync(
            source.Id,
            Reference(extraTarget.Id, "OneToOne"));

        // Assert
        AssertFailed(overLimitResult, 400);
    }

    [Test]
    public async Task AddReference_ShouldReturn400_WhenTypedSchemaNameIsTaken()
    {
        // Arrange
        var source = await CreateNamedAsync("Order");
        var target1 = await CreateNamedAsync("Customer");
        var target2 = await CreateNamedAsync("Customer Group");
        await AddReferenceAsync(source.Id, Reference(target1.Id, "OneToMany", "customer"));

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(
            source.Id, Reference(target2.Id, "OneToMany", "customer"));

        // Assert
        AssertFailed(result, 400);
        (await GetEntityAsync(source.Id)).References.Single().SchemaName.ShouldBe("customerIds");
    }

    #endregion

    private async Task<EntityDefinitionDto> CreateEntityAsync(CreateEntityDefinitionDto request)
    {
        var result = await _client.SafeCreateEntityDefinitionAsync(request);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private async Task<EntityDefinitionDto> CreateNamedAsync(string prefix)
    {
        return await CreateEntityAsync(NewCreateDto(displayName: $"{prefix} {Guid.CreateVersion7():N}"));
    }

    private async Task AssertCreateFailedAsync(CreateEntityDefinitionDto request, int statusCode)
    {
        AssertFailed(await _client.SafeCreateEntityDefinitionAsync(request), statusCode);
    }

    private async Task<EntityDefinitionDto> UpdateEntityAsync(Guid id, UpdateEntityDefinitionDto request)
    {
        var result = await _client.SafeUpdateEntityDefinitionAsync(id, request);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private async Task AssertUpdateFailedAsync(Guid id, UpdateEntityDefinitionDto request, int statusCode)
    {
        AssertFailed(await _client.SafeUpdateEntityDefinitionAsync(id, request), statusCode);
    }

    private async Task<EntityDefinitionDto> GetEntityAsync(Guid id)
    {
        var result = await _client.SafeGetEntityDefinitionAsync(id);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private async Task<EntityDefinitionDto> AddReferenceAsync(Guid id, CreateEntityReferenceDto request)
    {
        var result = await _client.SafeAddEntityReferenceAsync(id, request);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private async Task CreateTaggedEntitiesAsync(string tag, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await CreateEntityAsync(NewCreateDto(tags: [tag]));
        }
    }

    private static UpdateEntityDefinitionDto CreateValidUpdateDto(long eTag)
    {
        return Update(eTag, displayName: "After Update", description: "Updated description", fields:
        [
            Field("New Field", "Number")
        ], tags: ["updated"]);
    }

    private async Task<EntityDefinitionDto> CreateLifecycleEntityAsync()
    {
        return await CreateEntityAsync(NewCreateDto(
            displayName: $"Lifecycle Entity {Guid.CreateVersion7():N}",
            description: "Initial description",
            fields: [Field("Name", "String")],
            tags: ["lifecycle"]));
    }

    private async Task AssertFetchedLifecycleEntityAsync(EntityDefinitionDto created)
    {
        created.Id.ShouldNotBe(Guid.Empty);
        var fetched = await GetEntityAsync(created.Id);
        fetched.DisplayName.ShouldBe(created.DisplayName);
        fetched.Fields.Count.ShouldBe(1);
    }

    private async Task<EntityDefinitionDto> UpdateLifecycleEntityAsync(EntityDefinitionDto created)
    {
        var fetched = await GetEntityAsync(created.Id);
        var updated = await UpdateEntityAsync(created.Id, CreateLifecycleUpdateDto(fetched.ETag));
        updated.ETag.ShouldNotBe(fetched.ETag);
        updated.Description.ShouldBe("Updated description");
        updated.Fields.Count.ShouldBe(2);
        return updated;
    }

    private static UpdateEntityDefinitionDto CreateLifecycleUpdateDto(long eTag)
    {
        return Update(eTag, displayName: $"Updated Lifecycle {Guid.CreateVersion7():N}", description: "Updated description", fields:
        [
            Field("Name", "String", schemaName: "name"),
            Field("Age", "Number")
        ], tags: ["lifecycle", "updated"]);
    }

    private async Task AssertRefetchedLifecycleEntityAsync(Guid id)
    {
        var refetched = await GetEntityAsync(id);
        refetched.Description.ShouldBe("Updated description");
        refetched.Fields.Count.ShouldBe(2);
        refetched.Tags.ShouldContain("updated");
    }

    private async Task DeleteAndAssertMissingAsync(Guid id)
    {
        (await _client.SafeDeleteEntityDefinitionAsync(id)).IsSuccess.ShouldBeTrue();
        AssertFailed(await _client.SafeGetEntityDefinitionAsync(id), 404);
    }

    private async Task FillReferencesToLimitAsync(Guid sourceId)
    {
        var targetIds = await CreateTargetIdsAsync(EntityDefinitionLimits.MaxReferencesPerEntity);
        await AddOneToOneReferencesAsync(sourceId, targetIds);
    }

    private async Task<List<Guid>> CreateTargetIdsAsync(int count)
    {
        var targetIds = new List<Guid>();
        for (var i = 0; i < count; i++)
        {
            targetIds.Add((await CreateNamedAsync("Target")).Id);
        }

        return targetIds;
    }

    private static string GetFieldType(FieldDefinitionDto field) => field.Type;

    private static string FormatTag(int index) => $"tag{index}";

    private async Task<EntityDefinitionDto> CreateTwoFieldEntityAsync()
    {
        var created = await CreateEntityAsync(NewCreateDto(fields:
        [
            Field("Keep Me", "String"),
            Field("Remove Me", "Number")
        ]));
        created.Fields.Count.ShouldBe(2);
        return created;
    }

    private static void AssertKeptFieldOnly(EntityDefinitionDto updated)
    {
        updated.Fields.Count.ShouldBe(1);
        updated.Fields[0].SchemaName.ShouldBe("keepMe");
    }

    private Task<Result<EntityDefinitionDto>> CreateWithSchemaNameAsync(string schemaName)
    {
        var dto = NewCreateDto(displayName: schemaName);
        dto.SchemaName = schemaName;

        return _client.SafeCreateEntityDefinitionAsync(dto);
    }

    private async Task AddOneToOneReferencesAsync(Guid sourceId, List<Guid> targetIds)
    {
        foreach (var targetId in targetIds)
        {
            await AddReferenceAsync(sourceId, Reference(targetId, "OneToOne"));
        }
    }
}