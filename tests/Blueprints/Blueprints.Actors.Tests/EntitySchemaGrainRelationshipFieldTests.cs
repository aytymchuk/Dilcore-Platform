using Dilcore.Blueprints.Domain.Entities;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using FluentResults;
using Moq;
using Orleans.Runtime;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntitySchemaGrainRelationshipFieldTests
{
    private readonly Guid _tenantId = Guid.CreateVersion7();
    private Guid _orderId;
    private Guid _customerId;
    private EntitySchemaClusterFixture _fixture = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new EntitySchemaClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [SetUp]
    public void SetUp()
    {
        EntitySchemaTestStore.Reset();
        _orderId = Guid.CreateVersion7();
        _customerId = Guid.CreateVersion7();
        OrleansTenantContextAccessor.SetTenantContext(new TenantContext(_tenantId, "tenant", "tenant_store"));
    }

    [TearDown]
    public void TearDown() => RequestContext.Clear();

    [Test]
    public async Task GetRelationshipFieldsAsync_ManyToOne_ShouldStoreOnTheManySide()
    {
        // Arrange
        Setup(_orderId, "order", Side("customerId", EntityReferenceType.ManyToOne, _customerId, "customer", "orderIds"));
        Setup(_customerId, "customer", Side("orderIds", EntityReferenceType.OneToMany, _orderId, "order", "customerId"));

        // Act
        var order = await ReadAsync("order");
        var customer = await ReadAsync("customer");

        // Assert
        order.ShouldHaveSingleItem().ShouldBe(StoredCustomer());
        customer.ShouldHaveSingleItem().ShouldBe(ComputedOrders());
    }

    private static RelationshipFieldGrainDto StoredCustomer() =>
        new()
        {
            Name = "customerId",
            IsStored = true,
            RelatedEntitySchemaName = "customer",
            CounterpartName = "orderIds"
        };

    private static RelationshipFieldGrainDto ComputedOrders() =>
        new()
        {
            Name = "orderIds",
            IsMany = true,
            RelatedEntitySchemaName = "order",
            CounterpartName = "customerId"
        };

    [Test]
    public async Task GetRelationshipFieldsAsync_OldOneToOne_ShouldStoreOnTheDeclaringSideOnly()
    {
        // Arrange
        Setup(_orderId, "user", Side("profile", EntityReferenceType.OneToOne, _customerId, "profile", "user"));
        Setup(_customerId, "profile", Side("user", EntityReferenceType.OneToOne, _orderId, "user", null));

        // Act
        var declaring = (await ReadAsync("user")).ShouldHaveSingleItem();
        var other = (await ReadAsync("profile")).ShouldHaveSingleItem();

        // Assert
        declaring.IsStored.ShouldBeTrue();
        declaring.IsOneToOne.ShouldBeTrue();
        other.IsStored.ShouldBeFalse();
        other.CounterpartName.ShouldBe("profile");
    }

    [Test]
    public async Task GetRelationshipFieldsAsync_OldSelfOneToOne_ShouldStoreOnTheFirstSide()
    {
        // Arrange
        Setup(
            _orderId,
            "person",
            Side("spouse", EntityReferenceType.OneToOne, _orderId, "person", "partner"),
            Side("partner", EntityReferenceType.OneToOne, _orderId, "person", "spouse"));

        // Act
        var result = await ReadAsync("person");

        // Assert
        result.Select(IsStoredSide).ShouldBe([true, false]);
    }

    [Test]
    public async Task GetRelationshipFieldsAsync_WithoutTheOtherSide_ShouldLeaveOutAComputedField()
    {
        // Arrange
        Setup(_orderId, "order", Side("lines", EntityReferenceType.OneToMany, _customerId, "line", "order"));
        Setup(_customerId, "line");

        // Act
        var result = await ReadAsync("order");

        // Assert
        result.ShouldBeEmpty();
    }

    [Test]
    public async Task GetRelationshipFieldsAsync_UnknownEntity_ShouldBeEmpty()
    {
        // Arrange
        EntitySchemaTestStore.Repository
            .Setup(x => x.GetBySchemaNameAsync("unknown", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<EntityDefinition?>(null));

        // Act
        var result = await ReadAsync("unknown");

        // Assert
        result.ShouldBeEmpty();
    }

    private Task<RelationshipFieldGrainDto[]> ReadAsync(string schemaName) =>
        _fixture.Cluster.GrainFactory
            .GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenantId))
            .GetRelationshipFieldsAsync(schemaName);

    private static bool IsStoredSide(RelationshipFieldGrainDto field) => field.IsStored;

    private static EntityReference Side(
        string name, EntityReferenceType type, Guid relatedId, string related, string? reverse) =>
        new()
        {
            SchemaName = name,
            ReferenceType = type,
            RelatedEntityDefinitionId = relatedId,
            RelatedEntitySchemaName = related,
            ReverseSchemaName = reverse
        };

    private static void Setup(Guid id, string schemaName, params EntityReference[] sides)
    {
        var entity = new EntityDefinition([], sides) { Id = id, SchemaName = schemaName, DisplayName = schemaName };
        var result = Result.Ok<EntityDefinition?>(entity);
        EntitySchemaTestStore.Repository
            .Setup(x => x.GetBySchemaNameAsync(schemaName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        EntitySchemaTestStore.Repository
            .Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }
}