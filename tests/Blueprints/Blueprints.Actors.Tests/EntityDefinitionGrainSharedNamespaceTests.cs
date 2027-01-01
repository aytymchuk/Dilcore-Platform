using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>A field and a relationship cannot share a schema name, also along the chain.</summary>
[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainSharedNamespaceTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task AddReferenceAsync_NameOfAField_ShouldNumberTheGeneratedAndRefuseTheTyped()
    {
        // Arrange
        var (order, orderId) = await CreateWithFieldsAsync("Order", "customerId");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");

        // Act
        var typed = await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "customer"));
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));

        // Assert
        typed.ErrorCode.ShouldBe(EntityDefinitionGrainResult.SchemaNameTakenCode);
        typed.ErrorMessage.ShouldBe("\"Order\" already has a field with the schema name \"customerId\".");
        (await ReadNamesAsync(order)).ShouldBe(["customer2Id"]);
    }

    [Test]
    public async Task AddReferenceAsync_NameOfARemovedFieldOfTheRelatedOne_ShouldRefuseAtThatSide()
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateWithFieldsAsync("Customer", "orderIds");
        await UpdateFieldsAsync(customer, []);

        // Act
        var result = await Gate(Cluster).AddAsync(
            orderId, Add(customerId, "Customer") with { RequestedReverseSchemaName = "order" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedSchemaNameTakenCode);
        result.ErrorMessage.ShouldBe(
            "\"Customer\" already used and removed a field with the schema name \"orderIds\".");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AddReferenceAsync_NameOfAFieldAlongTheChain_ShouldNumberOrRefuse(bool isTyped)
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var chain = new ReferenceChain { Fields = [Taken("customerId")] };
        var command = Add(customerId, "Customer", isTyped ? "customer" : null) with { Chain = chain };

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, command);

        // Assert
        result.IsSuccess.ShouldBe(!isTyped);
        (await ReadNamesAsync(order)).ShouldBe(isTyped ? [] : ["customer2Id"]);
    }

    [TestCase("customerId", false)]
    [TestCase("customerId", true)]
    public async Task UpdateAsync_TypedFieldWithTheNameOfASide_ShouldBeRefused(string name, bool isRemoved)
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));
        await RemoveSideAsync(orderId, name, isRemoved);

        // Act
        var result = await UpdateFieldsAsync(order, [Field("Buyer", name)]);

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorPath.ShouldBe("fields[0].schemaName");
    }

    [Test]
    public async Task UpdateAsync_TypedFieldWithARelationshipNameOfTheChain_ShouldBeRefused()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var taken = Taken("customerId") with { IsRelationship = true };

        // Act
        var result = await UpdateFieldsAsync(order, [Field("Buyer", "customerId")], taken);

        // Assert
        result.ErrorMessage.ShouldBe("\"Contact\" already has a relationship with the schema name \"customerId\".");
    }

    [Test]
    public async Task UpdateAsync_GeneratedFieldWithTheNameOfASide_ShouldBeNumberedOnce()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));

        // Act
        await UpdateFieldsAsync(order, [Field("Customer id")]);
        var again = await UpdateFieldsAsync(order, [Field("Customer id")]);

        // Assert
        again.Entity!.Fields.Select(NameOf).ShouldBe(["customerId2"]);
    }

    [TestCase("", true)]
    [TestCase("customerId", false)]
    public async Task CreateAsync_FieldWithARelationshipNameOfABase_ShouldNumberOrRefuse(string typed, bool isAccepted)
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var command = EntityDefinitionGrainCommands.Create(fields: [Field("Customer id", typed)]) with
        {
            TakenFieldNames = [Taken("customerId") with { IsRelationship = true }]
        };

        // Act
        var result = await grain.CreateAsync(command);

        // Assert
        result.IsSuccess.ShouldBe(isAccepted);
        (result.Entity?.Fields.Select(NameOf) ?? []).ShouldBe(isAccepted ? ["customerId2"] : []);
    }

    [TestCase(null, true)]
    [TestCase("customer", false)]
    public async Task CreateEntityAsync_FieldAndRelationshipTogether_ShouldNumberOrRefuse(string? typed, bool isAccepted)
    {
        // Arrange
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var command = EntityDefinitionGrainCommands.Create(
            displayName: "Order",
            fields: [Field("Customer id", "customerId")],
            references: [Parameter(customerId, "ManyToOne", typed)]);

        // Act
        var result = await Gate(Cluster).CreateEntityAsync(Guid.CreateVersion7(), command);

        // Assert
        result.IsSuccess.ShouldBe(isAccepted);
        (result.Entity?.References.Select(SchemaNameOf) ?? []).ShouldBe(isAccepted ? ["customer2Id"] : []);
    }

    [Test]
    public async Task CreateEntityAsync_RelationshipToTheBaseWithTheNameOfANewField_ShouldBeNumbered()
    {
        // Arrange
        var (contact, contactId) = await CreateEntityAsync(Cluster, "Contact");
        var reference = Parameter(contactId, "ManyToOne") with
        {
            Chain = new ReferenceChain { BaseIds = [contactId] }
        };
        var command = EntityDefinitionGrainCommands.Create(
            displayName: "Person", extendsEntityId: contactId,
            fields: [Field("Person ids", "personIds")], references: [reference]);

        // Act
        await Gate(Cluster).CreateEntityAsync(Guid.CreateVersion7(), command);

        // Assert
        (await ReadNamesAsync(contact)).ShouldBe(["person2Ids"]);
    }

    [Test]
    public async Task CreateEntityAsync_TypedReverseNameOnTheBase_ShouldNumberTheNewField()
    {
        // Arrange
        var (_, contactId) = await CreateEntityAsync(Cluster, "Contact");
        var reference = Parameter(contactId, "ManyToOne") with
        {
            RequestedReverseSchemaName = "member",
            Chain = new ReferenceChain { BaseIds = [contactId] }
        };
        var id = Guid.CreateVersion7();
        var command = EntityDefinitionGrainCommands.Create(
            displayName: "Person", extendsEntityId: contactId,
            fields: [Field("Member ids")], references: [reference]);

        // Act
        var result = await Gate(Cluster).CreateEntityAsync(id, command);

        // Assert
        result.Entity!.Fields.Single().SchemaName.ShouldBe("memberIds2");
    }

    [Test]
    public async Task AddReferenceAsync_SuggestedReservedName_ShouldBeNumbered()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, tenantId) = await CreateEntityAsync(Cluster, "Tenant");

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, Add(tenantId, "Tenant"));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        (await ReadNamesAsync(order)).ShouldBe(["tenant2Id"]);
    }

    [Test]
    public async Task UpdateAsync_DefinitionThatAlreadyClashes_ShouldBeSaved()
    {
        // Arrange
        var (order, _) = await CreateWithFieldsAsync("Order", "buyer");
        await AddOldSideAsync(order, Guid.CreateVersion7(), "buyer");

        // Act
        var result = await UpdateFieldsAsync(order, [Field("Buyer", "buyer")]);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Entity!.References.Select(SchemaNameOf).ShouldBe(["buyer"]);
    }

    private static FieldDefinitionGrainDto Field(string displayName, string schemaName = "") =>
        FieldDefinitionGrainDtoFactory.Create(schemaName, displayName, "String");

    private static string NameOf(FieldDefinitionGrainDto field) => field.SchemaName;

    private static TakenFieldName Taken(string schemaName) =>
        new() { SchemaName = schemaName, OwnerDisplayName = "Contact" };

    private async Task<(IEntityDefinitionGrain Grain, Guid Id)> CreateWithFieldsAsync(string name, string field)
    {
        var id = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster, id);
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: name, fields: [Field(field, field)]));
        return (grain, id);
    }

    private static async Task<EntityDefinitionGrainResult> UpdateFieldsAsync(
        IEntityDefinitionGrain grain, FieldDefinitionGrainDto[] fields, params TakenFieldName[] taken) =>
        await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand
        {
            ETag = await ETagAsync(grain),
            Fields = fields,
            Tags = [],
            TakenFieldNames = taken
        });

    private async Task RemoveSideAsync(Guid entityId, string schemaName, bool isRemoved)
    {
        if (isRemoved)
        {
            await RemoveAsync(Cluster, entityId, schemaName);
        }
    }
}