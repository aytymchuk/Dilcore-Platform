using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Domain.Entities.Fields;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using FluentResults;
using Moq;
using Orleans.Runtime;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntitySchemaGrainTests
{
    private readonly Guid _tenantId = Guid.CreateVersion7();
    private EntitySchemaClusterFixture _fixture = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new EntitySchemaClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [SetUp]
    public void SetUp()
    {
        EntitySchemaTestStore.Reset();
        SetCurrentTenant(_tenantId);
    }

    [TearDown]
    public void TearDown() => RequestContext.Clear();

    [Test]
    public async Task GetBySchemaNameAsync_WhenEntityExistsWithoutBase_ShouldReturnMappedSchemaFromRepositoryScope()
    {
        // Arrange
        var entity = CreateEntityWithAddress();
        SetupBySchemaName("customer", Result.Ok<EntityDefinition?>(entity));
        SetupById(entity.Id, Result.Ok<EntityDefinition?>(entity));

        // Act
        var result = await GetGrain(_tenantId).GetBySchemaNameAsync("customer");

        // Assert
        AssertCustomerWithAddress(result, entity.Id);
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenEntityHasBases_ShouldCombineOwnAndInheritedWithOwnWinningDuplicates()
    {
        // Arrange
        SetupThreeLevelHierarchy();

        // Act
        var result = await GetGrain(_tenantId).GetBySchemaNameAsync("vipCustomer");

        // Assert
        var fields = result.ShouldNotBeNull().Fields;
        fields.Select(SchemaNameOf).ShouldBe(["CODE", "email", "notes", "tier", "region"]);
        fields.Select(DisplayNameOf).ShouldBe(["Child Code", "Email", "Parent Notes", "Tier", "Region"]);
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenEntityIsAbstract_ShouldPreserveIsAbstract()
    {
        // Arrange
        var entity = new EntityDefinition { Id = Guid.CreateVersion7(), SchemaName = "party", DisplayName = "Party", IsAbstract = true };
        SetupBySchemaName("party", Result.Ok<EntityDefinition?>(entity));
        SetupById(entity.Id, Result.Ok<EntityDefinition?>(entity));

        // Act
        var result = await GetGrain(_tenantId).GetBySchemaNameAsync("party");

        // Assert
        result.ShouldNotBeNull().IsAbstract.ShouldBeTrue();
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenEntityDoesNotExist_ShouldReturnNull()
    {
        // Arrange
        SetupBySchemaName("unknown", Result.Ok<EntityDefinition?>(null));

        // Act
        var result = await GetGrain(_tenantId).GetBySchemaNameAsync("unknown");

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenRepositoryReadFails_ShouldThrow()
    {
        // Arrange
        SetupBySchemaName("customer", Result.Fail<EntityDefinition?>("storage down"));

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(CallCustomerAsync);

        Task CallCustomerAsync() => GetGrain(_tenantId).GetBySchemaNameAsync("customer");
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenBaseIsMissing_ShouldThrow()
    {
        // Arrange
        var missingBaseId = Guid.CreateVersion7();
        var child = CreateNamedEntity("child", missingBaseId);
        SetupBySchemaName("child", Result.Ok<EntityDefinition?>(child));
        SetupById(child.Id, Result.Ok<EntityDefinition?>(child));
        SetupById(missingBaseId, Result.Ok<EntityDefinition?>(null));

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(CallChildAsync);
        exception.Message.ShouldContain("incomplete");

        Task CallChildAsync() => GetGrain(_tenantId).GetBySchemaNameAsync("child");
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenBaseChainCycles_ShouldStop()
    {
        // Arrange
        SetupCyclicHierarchy();

        // Act
        var result = await GetGrain(_tenantId).GetBySchemaNameAsync("alpha");

        // Assert
        result.ShouldNotBeNull().SchemaName.ShouldBe("alpha");
    }

    [Test]
    public async Task GetBySchemaNameAsync_WithRelationships_ShouldReturnOwnAndInheritedSides()
    {
        // Arrange
        var basis = CreateRelated("party", null, CreateOrderReference());
        var child = CreateRelated("customer", basis.Id, CreateOrderReference() with { SchemaName = "invoices" });
        SetupBySchemaName("customer", Result.Ok<EntityDefinition?>(child));
        SetupById(child.Id, Result.Ok<EntityDefinition?>(child));
        SetupById(basis.Id, Result.Ok<EntityDefinition?>(basis));

        // Act
        var result = await GetGrain(_tenantId).GetBySchemaNameAsync("customer");

        // Assert
        var references = result.ShouldNotBeNull().References;
        references.Select(SideNameOf).ShouldBe(["invoices", "orders"]);
    }

    private IEntitySchemaGrain GetGrain(Guid tenantId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(tenantId));

    private static void SetCurrentTenant(Guid tenantId) =>
        OrleansTenantContextAccessor.SetTenantContext(new TenantContext(tenantId, "tenant", "tenant_store"));

    private static void SetupBySchemaName(string schemaName, Result<EntityDefinition?> result) =>
        EntitySchemaTestStore.Repository
            .Setup(x => x.GetBySchemaNameAsync(schemaName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private static void SetupById(Guid id, Result<EntityDefinition?> result) =>
        EntitySchemaTestStore.Repository
            .Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private static EntityDefinition CreateEntityWithAddress()
    {
        var address = new ComplexFieldDefinition
        {
            SchemaName = "address",
            DisplayName = "Address",
            Type = FieldType.Object,
            Fields = [Field("city", "City")]
        };
        return new EntityDefinition([address], [CreateOrderReference()])
        {
            Id = Guid.CreateVersion7(),
            SchemaName = "customer",
            DisplayName = "Customer"
        };
    }

    private static EntityReference CreateOrderReference() =>
        new()
        {
            SchemaName = "orders",
            ReferenceType = EntityReferenceType.OneToMany,
            RelatedEntityDefinitionId = Guid.CreateVersion7(),
            RelatedEntitySchemaName = "order"
        };

    private static void AssertCustomerWithAddress(EntityDefinitionGrainDto? result, Guid expectedId)
    {
        var dto = result.ShouldNotBeNull();
        dto.Id.ShouldBe(expectedId);
        dto.SchemaName.ShouldBe("customer");
        dto.DisplayName.ShouldBe("Customer");
        dto.IsAbstract.ShouldBeFalse();
        var address = dto.Fields.ShouldHaveSingleItem();
        address.SchemaName.ShouldBe("address");
        address.Fields.ShouldNotBeNull().ShouldHaveSingleItem().SchemaName.ShouldBe("city");
    }

    private static void SetupThreeLevelHierarchy()
    {
        var grand = CreateNamedEntity("record", null, Field("code", "Grand Code"), Field("notes", "Grand Notes"), Field("region", "Region"));
        var parent = CreateNamedEntity("customer", grand.Id, Field("notes", "Parent Notes"), Field("tier", "Tier"));
        var child = CreateNamedEntity("vipCustomer", parent.Id, Field("CODE", "Child Code"), Field("email", "Email"));
        SetupBySchemaName("vipCustomer", Result.Ok<EntityDefinition?>(child));
        SetupById(child.Id, Result.Ok<EntityDefinition?>(child));
        SetupById(parent.Id, Result.Ok<EntityDefinition?>(parent));
        SetupById(grand.Id, Result.Ok<EntityDefinition?>(grand));
    }

    private static EntityDefinition CreateNamedEntity(string schemaName, Guid? baseId, params FieldDefinition[] fields) =>
        new(fields)
        {
            Id = Guid.CreateVersion7(),
            SchemaName = schemaName,
            DisplayName = schemaName,
            ExtendsEntityId = baseId
        };

    private static void SetupCyclicHierarchy()
    {
        var alphaId = Guid.CreateVersion7();
        var betaId = Guid.CreateVersion7();
        var alpha = new EntityDefinition { Id = alphaId, SchemaName = "alpha", DisplayName = "Alpha", ExtendsEntityId = betaId };
        var beta = new EntityDefinition { Id = betaId, SchemaName = "beta", DisplayName = "Beta", ExtendsEntityId = alphaId };
        SetupBySchemaName("alpha", Result.Ok<EntityDefinition?>(alpha));
        SetupById(betaId, Result.Ok<EntityDefinition?>(beta));
        SetupById(alphaId, Result.Ok<EntityDefinition?>(alpha));
    }

    private static EntityDefinition CreateRelated(string schemaName, Guid? baseId, EntityReference side) =>
        new([], [side])
        {
            Id = Guid.CreateVersion7(),
            SchemaName = schemaName,
            DisplayName = schemaName,
            ExtendsEntityId = baseId
        };

    private static string SideNameOf(EntityReferenceGrainDto side) => side.SchemaName;

    private static FieldDefinition Field(string schemaName, string displayName) =>
        new() { SchemaName = schemaName, DisplayName = displayName, Type = FieldType.String };

    private static string SchemaNameOf(FieldDefinitionGrainDto field) => field.SchemaName;

    private static string DisplayNameOf(FieldDefinitionGrainDto field) => field.DisplayName;
}