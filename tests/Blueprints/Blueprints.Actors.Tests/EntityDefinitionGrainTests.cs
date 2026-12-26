using Orleans.TestingHost;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _fixture = new ClusterFixture();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _fixture.Dispose();
    }

    private IEntityDefinitionGrain GetGrain() =>
        EntityDefinitionGrainSetup.GetGrain(Cluster);

    #region CreateAsync

    [Test]
    public async Task CreateAsync_ShouldSucceed_WhenGrainIsNew()
    {
        var grain = GetGrain();
        var command = EntityDefinitionGrainCommands.Create();

        var result = await grain.CreateAsync(command);

        EntityDefinitionGrainAssertions.AssertCreatedCustomerProfile(result);
    }

    [Test]
    public async Task CreateAsync_ShouldFail_WhenAlreadyExists()
    {
        var grain = GetGrain();
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create());

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Another Name"));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage.ShouldNotBeNullOrEmpty();
        result.ErrorMessage!.ShouldContain("already exists");
        result.Entity.ShouldBeNull();
    }

    [Test]
    public async Task CreateAsync_ShouldReturnValidation_WhenDisplayNameHasNoAlphanumeric()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "!!!"));

        EntityDefinitionGrainAssertions.AssertValidationFailure(result, "alphanumeric");
    }

    [Test]
    public async Task CreateAsync_ShouldReturnValidation_WhenEntitySchemaNameHasNoAlphanumeric()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Valid Name") with { SchemaName = "---" });

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorMessage!.ShouldContain("alphanumeric");
        result.Entity.ShouldBeNull();
    }

    [Test]
    public async Task CreateAsync_ShouldReturnValidation_WhenFieldSchemaNameHasNoAlphanumeric()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "Valid Entity",
            fields: [Field("---", "Some Field")]));

        EntityDefinitionGrainAssertions.AssertValidationFailure(result, "alphanumeric");
    }

    [Test]
    public async Task CreateAsync_ShouldReturnValidation_WhenDisplayNameProducesReservedSchemaName()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Type"));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorMessage!.ShouldContain("is not valid");
        result.Entity.ShouldBeNull();
    }

    [Test]
    public async Task CreateAsync_ShouldReturnValidation_WhenDisplayNameProducesInvalidFormatSchemaName()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "123 Entity"));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorMessage!.ShouldContain("is not valid");
        result.Entity.ShouldBeNull();
    }

    [Test]
    public async Task CreateAsync_ShouldGenerateSchemaName_FromDisplayName()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "  Order  Line Item! "));

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.SchemaName.ShouldBe("orderLineItem");
    }

    [Test]
    public async Task CreateAsync_ShouldPreserveAllProperties()
    {
        var grain = GetGrain();
        var extendsId = Guid.CreateVersion7();

        var result = await grain.CreateAsync(CreateContactCommand(extendsId));

        result.IsSuccess.ShouldBeTrue();
        EntityDefinitionGrainAssertions.AssertPreservedContact(result.Entity!, extendsId);
    }

    [Test]
    public async Task CreateAsync_ShouldRejectDuplicateFieldSchemaNames()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "DupCreateTest",
            fields: [Field("", "Same Name"), Field("", "Same Name", "Number")]));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorMessage!.ShouldContain("Duplicate field schema name");
    }

    [Test]
    public async Task CreateAsync_ShouldRejectDuplicateFieldSchemaNames_CaseInsensitive()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "CaseInsensitiveDupTest",
            fields: [Field("fieldA", "Field A"), Field("FIELDA", "Field A Again", "Number")]));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage!.ShouldContain("Duplicate field schema name 'FIELDA'");
    }

    [Test]
    public async Task CreateAsync_ShouldPreserveExplicitSchemaName()
    {
        var grain = GetGrain();
        var command = EntityDefinitionGrainCommands.Create(displayName: "Ignore Me") with { SchemaName = "explicitName" };

        var result = await grain.CreateAsync(command);

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.SchemaName.ShouldBe("explicitName");
    }

    [Test]
    public async Task CreateAsync_ShouldPreserveExplicitFieldSchemaNames()
    {
        var grain = GetGrain();
        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "FieldPreserveTest",
            fields: [Field("customField", "Some Display")]));

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.Fields[0].SchemaName.ShouldBe("customField");
    }

    [Test]
    public async Task CreateAsync_ShouldRejectReservedFieldSchemaNames()
    {
        var grain = GetGrain();

        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "ReservedTest",
            fields: [Field("createdAt", "Created At", "DateTime")]));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage!.ShouldContain("Field schema name 'createdAt' is reserved.");
    }

    [Test]
    public async Task CreateAsync_WithReferences_ShouldStoreReverseReferences_WithCorrectTypeAndSchemaName()
    {
        var (sourceGrain, targetGrain, sourceId, targetId) =
            await CreateOrderCustomerPairAsync();

        var result = await sourceGrain.CreateAsync(CreateOrderWithCustomerReference(targetId));

        result.IsSuccess.ShouldBeTrue();
        EntityDefinitionGrainAssertions.AssertForwardCustomerReference(result.Entity!, targetId);
        EntityDefinitionGrainAssertions.AssertReverseReference(
            await targetGrain.GetAsync(), "order", "ManyToOne", sourceId, "order");
    }

    #endregion

    #region GetAsync

    [Test]
    public async Task GetAsync_ShouldReturnNull_WhenNotExists()
    {
        var grain = GetGrain();

        var result = await grain.GetAsync();

        result.ShouldBeNull();
    }

    [Test]
    public async Task GetAsync_ShouldReturnDto_WhenExists()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Invoice"));

        var result = await grain.GetAsync();

        result.ShouldNotBeNull();
        result.Id.ShouldBe(createResult.Entity!.Id);
        result.DisplayName.ShouldBe("Invoice");
        result.SchemaName.ShouldBe("invoice");
    }

    [Test]
    public async Task GetAsync_ShouldPersistState_AcrossGrainReferences()
    {
        var grainId = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Product"));

        var newRef = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        var result = await newRef.GetAsync();

        result.ShouldNotBeNull();
        result.DisplayName.ShouldBe("Product");
    }

    #endregion

    #region UpdateAsync

    [Test]
    public async Task UpdateAsync_ShouldFail_WhenNotExists()
    {
        var grain = GetGrain();

        var result = await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand
        {
            Description = "Anything"
        });

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NotFoundCode);
        result.ErrorMessage!.ShouldContain("does not exist");
    }

    [Test]
    public async Task UpdateAsync_ShouldFail_WhenETagMismatch()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create());

        var result = await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand
        {
            ETag = createResult.Entity!.ETag + 999,
            Description = "Should not apply"
        });

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ETagMismatchCode);
        result.ErrorMessage!.ShouldContain("ETag mismatch");
    }

    [Test]
    public async Task UpdateAsync_ShouldUpdateAllProperties()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Old Name"));

        var result = await grain.UpdateAsync(CreateFullUpdateCommand(createResult.Entity!.ETag));

        result.IsSuccess.ShouldBeTrue();
        EntityDefinitionGrainAssertions.AssertUpdatedAllProperties(result.Entity!, createResult.Entity!.Id);
    }

    [Test]
    public async Task UpdateAsync_ShouldNotChangeSchemaName_EvenWhenDisplayNameChanges()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Original"));

        var result = await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand
        {
            ETag = createResult.Entity!.ETag,
            DisplayName = "Completely Different Name",
            Description = "Changed description"
        });

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.DisplayName.ShouldBe("Completely Different Name");
        result.Entity!.SchemaName.ShouldBe("original");
    }

    [Test]
    public async Task UpdateAsync_ShouldPreserveDisplayName_WhenNotProvided()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Keep This"));

        var result = await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand
        {
            ETag = createResult.Entity!.ETag,
            Description = "Changed description"
        });

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.DisplayName.ShouldBe("Keep This");
        result.Entity!.SchemaName.ShouldBe("keepThis");
    }

    [Test]
    public async Task UpdateAsync_ShouldNotChangeExtendsEntityId()
    {
        var grain = GetGrain();
        var extendsId = Guid.CreateVersion7();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "Child Entity",
            extendsEntityId: extendsId));

        var result = await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand
        {
            ETag = createResult.Entity!.ETag,
            Description = "Updated"
        });

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.ExtendsEntityId.ShouldBe(extendsId);
    }

    [Test]
    public async Task UpdateAsync_ShouldPreserveExistingFieldSchemaNames()
    {
        var grain = GetGrain();
        var created = await CreateNamedFieldsAsync(grain);

        var result = await grain.UpdateAsync(CreatePreservedFieldUpdate(created.ETag));

        result.IsSuccess.ShouldBeTrue();
        EntityDefinitionGrainAssertions.AssertPreservedFieldSchemaNames(result.Entity!);
    }

    [Test]
    public async Task UpdateAsync_ShouldAdvanceUpdatedAt()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create());

        await Task.Delay(50);

        var updateResult = await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand
        {
            ETag = createResult.Entity!.ETag,
            Description = "Updated"
        });

        updateResult.Entity!.UpdatedAt.ShouldBeGreaterThan(createResult.Entity!.UpdatedAt);
        updateResult.Entity.CreatedAt.ShouldBe(createResult.Entity.CreatedAt);
    }

    [Test]
    public async Task UpdateAsync_ShouldTrackAddedFields()
    {
        var grain = GetGrain();
        var createResult = await CreateTrackedNameFieldAsync(grain);

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("name", "Name"), Field("", "Email")]));

        AssertAddedEmail(result);
    }

    [Test]
    public async Task UpdateAsync_ShouldTrackRemovedFields()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "Tracked",
            fields: [Field("", "Name"), Field("", "Phone")]));

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("name", "Name")]));

        AssertRemovedPhone(result);
    }

    [Test]
    public async Task UpdateAsync_ShouldTrackNoChanges_WhenFieldsAreSame()
    {
        var grain = GetGrain();
        var createResult = await CreateTrackedNameFieldAsync(grain);

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("name", "Name")]));

        result.IsSuccess.ShouldBeTrue();
        result.AddedFields.ShouldBeEmpty();
        result.RemovedFields.ShouldBeEmpty();
    }

    [Test]
    public async Task UpdateAsync_ShouldTrackMixedChanges()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "Tracked",
            fields: [Field("", "First Name"), Field("", "Last Name")]));

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("firstName", "First Name"), Field("", "Email Address")]));

        result.IsSuccess.ShouldBeTrue();
        result.AddedFields!.ShouldContain("emailAddress");
        result.RemovedFields!.ShouldContain("lastName");
    }

    [Test]
    public async Task UpdateAsync_ShouldRunMergeValidateAndCompute_ForNestedFields()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "Tracked",
            fields: [CreateAddressWithStreetAndZip()]));

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [CreateAddressWithStreetAndCity()]));

        AssertNestedFieldChanges(result);
    }

    [Test]
    public async Task UpdateAsync_ShouldRejectDuplicateFieldSchemaNames()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "DupTest"));

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("", "Same Name"), Field("", "Same Name", "Number")]));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorMessage!.ShouldContain("Duplicate field schema name");
    }

    [Test]
    public async Task UpdateAsync_ShouldRejectDuplicateFieldSchemaNames_CaseInsensitive()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "CaseDupUpdate"));

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("fieldX", "Field X"), Field("FIELDX", "Field X Again", "Number")]));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage!.ShouldContain("Duplicate field schema name 'FIELDX'");
    }

    [Test]
    public async Task UpdateAsync_ShouldRejectNestedDuplicateFieldSchemaNames()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "NestedDupUpdate"));

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("root", "Root", "Object", [Field("root", "Sub Root")])]));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage!.ShouldContain("Duplicate field schema name 'root'");
    }

    [Test]
    public async Task UpdateAsync_ShouldReturnValidation_WhenFieldSchemaNameHasNoAlphanumeric()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "UpdateSchemaTest"));

        var result = await grain.UpdateAsync(CreateFieldsUpdate(
            createResult.Entity!.ETag,
            [Field("---", "Invalid Schema")]));

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorMessage!.ShouldContain("alphanumeric");
    }

    #endregion

    #region DeleteAsync

    [Test]
    public async Task DeleteAsync_ShouldFail_WhenNotExists()
    {
        var grain = GetGrain();

        var result = await grain.DeleteAsync();

        result.IsSuccess.ShouldBeFalse();
        result.ErrorMessage!.ShouldContain("does not exist");
    }

    [Test]
    public async Task DeleteAsync_ShouldSucceed_WhenExists()
    {
        var grain = GetGrain();
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "ToDelete"));

        var result = await grain.DeleteAsync();

        result.IsSuccess.ShouldBeTrue();
        result.Entity.ShouldNotBeNull();
        result.Entity.Id.ShouldBe(createResult.Entity!.Id);
        result.Entity.DisplayName.ShouldBe("ToDelete");
    }

    [Test]
    public async Task DeleteAsync_ShouldFail_WhenReferencesExist()
    {
        var (sourceGrain, _, _, targetId) = await EntityDefinitionGrainSetup.CreateNamedPairAsync(
            Cluster, "Order", "Customer");
        var addReferenceResult = await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "customer", "OneToMany", "customer");
        addReferenceResult.IsSuccess.ShouldBeTrue();

        var deleteResult = await sourceGrain.DeleteAsync();

        deleteResult.IsSuccess.ShouldBeFalse();
        deleteResult.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        deleteResult.ErrorMessage.ShouldContain("references exist");
    }

    [Test]
    public async Task DeleteAsync_ShouldClearState_SoGetReturnsNull()
    {
        var grainId = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Ephemeral"));

        await grain.DeleteAsync();

        var freshRef = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        var result = await freshRef.GetAsync();
        result.ShouldBeNull();
    }

    [Test]
    public async Task DeleteAsync_ShouldAllowRecreation_AfterDeletion()
    {
        var grainId = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "First"));
        await grain.DeleteAsync();

        var freshGrain = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        var result = await freshGrain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Second"));

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.DisplayName.ShouldBe("Second");
    }

    #endregion

    #region AddReferenceAsync

    [Test]
    public async Task AddReferenceAsync_ShouldFail_WhenNotExists()
    {
        var grain = GetGrain();
        var relatedId = Guid.CreateVersion7();

        var result = await grain.AddReferenceAsync(new AddEntityReferenceGrainCommand
        {
            ReferenceType = "OneToOne",
            RelatedEntityDefinitionId = relatedId,
            RelatedEntitySchemaName = "customer"
        });

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NotFoundCode);
    }

    [Test]
    public async Task AddReferenceAsync_ShouldSucceed_WhenEntityExists()
    {
        var (sourceGrain, _, _, targetId) = await EntityDefinitionGrainSetup.CreateNamedPairAsync(
            Cluster, "Order", "Customer");

        var result = await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "customer", "OneToMany", "customer");

        result.IsSuccess.ShouldBeTrue();
        EntityDefinitionGrainAssertions.AssertForwardCustomerReference(result.Entity!, targetId);
    }

    [Test]
    public async Task AddReferenceAsync_ShouldStoreReverseReference_WithCorrectTypeAndSchemaName_WhenCrossEntity()
    {
        var (sourceGrain, targetGrain, sourceId, targetId) =
            await EntityDefinitionGrainSetup.CreateNamedPairAsync(Cluster, "Order", "Customer");

        var result = await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "customer", "OneToMany", "customer");

        result.IsSuccess.ShouldBeTrue();
        EntityDefinitionGrainAssertions.AssertReverseReference(
            await targetGrain.GetAsync(), "order", "ManyToOne", sourceId, "order");
    }

    [Test]
    public async Task AddReferenceAsync_ShouldStoreReverseReference_WithCorrectType_OneToOne()
    {
        var (sourceGrain, targetGrain, sourceId, targetId) =
            await EntityDefinitionGrainSetup.CreateNamedPairAsync(Cluster, "User", "Profile");

        await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "profile", "OneToOne", "profile");

        EntityDefinitionGrainAssertions.AssertReverseReference(
            await targetGrain.GetAsync(), "user", "OneToOne", sourceId, "user");
    }

    [Test]
    public async Task AddReferenceAsync_ShouldStoreReverseReference_WithCorrectType_ManyToOne()
    {
        var (sourceGrain, targetGrain, sourceId, targetId) =
            await EntityDefinitionGrainSetup.CreateNamedPairAsync(Cluster, "Order", "Customer");

        await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "customer", "ManyToOne", "customer");

        EntityDefinitionGrainAssertions.AssertReverseReference(
            await targetGrain.GetAsync(), "order", "OneToMany", sourceId, "order");
    }

    [Test]
    public async Task AddReferenceAsync_ShouldSucceed_WhenSelfReference()
    {
        var grainId = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Employee"));

        var result = await EntityDefinitionGrainSetup.AddReferenceAsync(
            grain, grainId, "manager", "ManyToOne", "employee");

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.References.Length.ShouldBe(2);
        result.Entity.References.ShouldContain(r => r.SchemaName == "manager");
        result.Entity.References.ShouldContain(r => r.SchemaName == "employee");
    }

    [Test]
    public async Task AddReferenceAsync_ShouldGenerateUniqueSchemaName_WhenDuplicateSchemaNameProvided()
    {
        var (sourceGrain, _, secondTargetId) = await CreateOrderWithTwoCustomersAsync();

        var result = await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, secondTargetId, "customer", "OneToOne", "customerGroup");

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.References.Length.ShouldBe(2);
        result.Entity.References[0].SchemaName.ShouldBe("customer");
        result.Entity.References[1].SchemaName.ShouldBe("customer2");
    }

    [Test]
    public async Task AddReferenceAsync_ShouldGenerateUniqueSchemaName_WhenSchemaNameIsEmpty()
    {
        var (sourceGrain, _, _, targetId) = await EntityDefinitionGrainSetup.CreateNamedPairAsync(
            Cluster, "Order", "Customer");

        var firstResult = await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "", "OneToMany", "customer");
        var secondResult = await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "", "OneToOne", "customer");

        AssertGeneratedOrderCustomerNames(firstResult, secondResult);
    }

    #endregion

    #region RemoveReferenceAsync

    [Test]
    public async Task RemoveReferenceAsync_ShouldFail_WhenNotExists()
    {
        var grain = GetGrain();

        var result = await grain.RemoveReferenceAsync(new RemoveEntityReferenceGrainCommand { SchemaName = "customer" });

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NotFoundCode);
    }

    [Test]
    public async Task RemoveReferenceAsync_ShouldFail_WhenEntityExistsButReferenceNotFound()
    {
        var grain = GetGrain();
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Order"));

        var result = await grain.RemoveReferenceAsync(new RemoveEntityReferenceGrainCommand { SchemaName = "nonexistent" });

        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NotFoundCode);
    }

    [Test]
    public async Task RemoveReferenceAsync_ShouldSucceed_WhenReferenceExists()
    {
        var (sourceGrain, _, _, targetId) = await EntityDefinitionGrainSetup.CreateNamedPairAsync(
            Cluster, "Order", "Customer");
        await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "customer", "OneToMany", "customer");

        var result = await sourceGrain.RemoveReferenceAsync(new RemoveEntityReferenceGrainCommand { SchemaName = "customer" });

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.References.ShouldBeEmpty();
    }

    [Test]
    public async Task RemoveReferenceAsync_ShouldSucceed_WhenSelfReference()
    {
        var grainId = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster, grainId);
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Employee"));
        await EntityDefinitionGrainSetup.AddReferenceAsync(grain, grainId, "manager", "ManyToOne", "employee");

        var result = await grain.RemoveReferenceAsync(new RemoveEntityReferenceGrainCommand { SchemaName = "manager" });

        result.IsSuccess.ShouldBeTrue();
        result.Entity!.References.ShouldBeEmpty();
    }

    [Test]
    public async Task RemoveReferenceAsync_ShouldRemoveReverseReference_WhenCrossEntity()
    {
        var (sourceGrain, targetGrain, _, targetId) = await EntityDefinitionGrainSetup.CreateNamedPairAsync(
            Cluster, "Order", "Customer");
        await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "customer", "OneToMany", "customer");

        var removeResult = await sourceGrain.RemoveReferenceAsync(
            new RemoveEntityReferenceGrainCommand { SchemaName = "customer" });

        removeResult.IsSuccess.ShouldBeTrue();
        var targetGet = await targetGrain.GetAsync();
        targetGet!.References.ShouldBeEmpty();
    }

    #endregion

    private static FieldDefinitionGrainDto Field(
        string schemaName,
        string displayName,
        string type = "String",
        FieldDefinitionGrainDto[]? fields = null) =>
        FieldDefinitionGrainDtoFactory.Create(schemaName, displayName, type, fields);

    private static CreateEntityDefinitionGrainCommand CreateContactCommand(Guid extendsId) =>
        EntityDefinitionGrainCommands.Create(
            displayName: "Contact",
            description: "A contact entity",
            isAbstract: true,
            extendsEntityId: extendsId,
            fields: [Field("", "First Name"), Field("", "Address", "Object", [Field("", "Street")])],
            tags: ["crm", "core"]);

    private async Task<(IEntityDefinitionGrain Source, IEntityDefinitionGrain Target, Guid SourceId, Guid TargetId)>
        CreateOrderCustomerPairAsync()
    {
        var targetId = Guid.CreateVersion7();
        var targetGrain = EntityDefinitionGrainSetup.GetGrain(Cluster, targetId);
        await targetGrain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Customer"));

        var sourceId = Guid.CreateVersion7();
        var sourceGrain = EntityDefinitionGrainSetup.GetGrain(Cluster, sourceId);
        return (sourceGrain, targetGrain, sourceId, targetId);
    }

    private static CreateEntityDefinitionGrainCommand CreateOrderWithCustomerReference(Guid targetId) =>
        EntityDefinitionGrainCommands.Create(
            displayName: "Order",
            schemaName: "order",
            references:
            [
                new EntityReferenceGrainParameter
                {
                    SchemaName = "customer",
                    ReferenceType = "OneToMany",
                    RelatedEntityDefinitionId = targetId
                }
            ]);

    private static UpdateEntityDefinitionGrainCommand CreateFullUpdateCommand(long eTag) => new()
    {
        ETag = eTag,
        DisplayName = "New Name",
        Description = "Updated description",
        IsAbstract = true,
        Fields = [Field("", "Email")],
        Tags = ["updated"]
    };

    private static async Task<EntityDefinitionGrainDto> CreateNamedFieldsAsync(IEntityDefinitionGrain grain)
    {
        var createResult = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "TestEntity",
            fields: [Field("", "First Name"), Field("", "Last Name")]));
        var created = createResult.Entity!;
        created.Fields[0].SchemaName.ShouldBe("firstName");
        created.Fields[1].SchemaName.ShouldBe("lastName");
        return created;
    }

    private static UpdateEntityDefinitionGrainCommand CreatePreservedFieldUpdate(long eTag) => new()
    {
        ETag = eTag,
        Fields =
        [
            Field("firstName", "Updated Display"),
            Field("lastName", "Also Updated"),
            Field("", "Email Address")
        ]
    };

    private static Task<EntityDefinitionGrainResult> CreateTrackedNameFieldAsync(IEntityDefinitionGrain grain) =>
        grain.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "Tracked",
            fields: [Field("", "Name")]));

    private static UpdateEntityDefinitionGrainCommand CreateFieldsUpdate(long eTag, FieldDefinitionGrainDto[] fields) => new()
    {
        ETag = eTag,
        Fields = fields
    };

    private static void AssertAddedEmail(EntityDefinitionGrainResult result)
    {
        result.IsSuccess.ShouldBeTrue();
        result.AddedFields.ShouldNotBeNull();
        result.AddedFields.ShouldContain("email");
        result.RemovedFields.ShouldNotBeNull();
        result.RemovedFields.ShouldBeEmpty();
    }

    private static void AssertRemovedPhone(EntityDefinitionGrainResult result)
    {
        result.IsSuccess.ShouldBeTrue();
        result.RemovedFields.ShouldNotBeNull();
        result.RemovedFields.ShouldContain("phone");
        result.AddedFields.ShouldNotBeNull();
        result.AddedFields.ShouldBeEmpty();
    }

    private static FieldDefinitionGrainDto CreateAddressWithStreetAndZip() =>
        Field("", "Address", "Object", [Field("", "Street"), Field("", "ZIP Code")]);

    private static FieldDefinitionGrainDto CreateAddressWithStreetAndCity() =>
        Field("address", "Address", "Object", [Field("street", "Street"), Field("", "City")]);

    private static void AssertNestedFieldChanges(EntityDefinitionGrainResult result)
    {
        result.IsSuccess.ShouldBeTrue();
        result.ErrorMessage.ShouldBeNull();
        result.AddedFields!.ShouldContain("city");
        result.RemovedFields!.ShouldContain("zipCode");
    }

    private async Task<(IEntityDefinitionGrain Source, IEntityDefinitionGrain Target, Guid SecondTargetId)>
        CreateOrderWithTwoCustomersAsync()
    {
        var (sourceGrain, targetGrain, _, targetId) =
            await EntityDefinitionGrainSetup.CreateNamedPairAsync(Cluster, "Order", "Customer");
        var secondTargetId = Guid.CreateVersion7();
        var secondTargetGrain = EntityDefinitionGrainSetup.GetGrain(Cluster, secondTargetId);
        await secondTargetGrain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Customer Group"));
        await EntityDefinitionGrainSetup.AddReferenceAsync(
            sourceGrain, targetId, "customer", "OneToMany", "customer");
        return (sourceGrain, targetGrain, secondTargetId);
    }

    private static void AssertGeneratedOrderCustomerNames(
        EntityDefinitionGrainResult firstResult,
        EntityDefinitionGrainResult secondResult)
    {
        firstResult.IsSuccess.ShouldBeTrue();
        secondResult.IsSuccess.ShouldBeTrue();
        secondResult.Entity!.References.Length.ShouldBe(2);
        secondResult.Entity.References[0].SchemaName.ShouldBe("orderCustomer");
        secondResult.Entity.References[1].SchemaName.ShouldBe("orderCustomer2");
    }
}
