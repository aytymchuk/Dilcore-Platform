using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

internal static class RelationshipSagaTestHelpers
{
    public static IEntityRelationshipGrain Gate(TestCluster cluster, Guid tenantId) =>
        cluster.GrainFactory.GetGrain<IEntityRelationshipGrain>(tenantId.ToString("D"));

    public static async Task<(IEntityDefinitionGrain Grain, Guid Id)> CreateEntityInTenantAsync(
        TestCluster cluster,
        Guid tenantId,
        string name)
    {
        var id = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(cluster, id, tenantId);
        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: name));
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        return (grain, id);
    }

    public static async Task<EntityReferenceGrainDto> SideInAsync(IEntityDefinitionGrain grain, string schemaName) =>
        (await grain.GetAsync())!.References.Single(side => side.SchemaName == schemaName);

    public static async Task<string[]> NamesInAsync(IEntityDefinitionGrain grain) =>
        (await grain.GetAsync())!.References.Select(EntityReferencePairs.SchemaNameOf).ToArray();

    public static async Task WaitUntilAsync(Func<Task<bool>> conditionAsync, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(5));
        await PollUntilAsync(conditionAsync, deadline);
    }

    public static EntityReferenceGrainDto BuildReference(
        Guid relatedId,
        string relatedSchemaName,
        string schemaName,
        string reverseSchemaName,
        bool ownsLink,
        string? name = null,
        string? description = null,
        Guid? relationshipId = null) => new()
        {
            SchemaName = schemaName,
            ReferenceType = ownsLink ? "ManyToOne" : "OneToMany",
            RelatedEntityDefinitionId = relatedId,
            RelatedEntitySchemaName = relatedSchemaName,
            ReverseSchemaName = reverseSchemaName,
            OwnsLink = ownsLink,
            Name = name,
            Description = description,
            RelationshipId = relationshipId ?? Guid.CreateVersion7()
        };

    public static PendingRelationshipChange BuildApplyingAdd(
        Guid tenantId, Guid sourceId, Guid targetId, EntityReferenceGrainDto forward, EntityReferenceGrainDto reverse) => new()
        {
            ChangeId = Guid.CreateVersion7(),
            TenantId = tenantId,
            TenantName = "tenant",
            TenantStorageIdentifier = "storage",
            Kind = PendingStepKind.AddReference,
            Phase = PendingChangePhase.Applying,
            SourceEntityId = sourceId,
            Steps = [Step(targetId, reverse), Step(sourceId, forward)],
            CreatedAtUtc = DateTime.UtcNow
        };

    public static async Task<(IEntityDefinitionGrain Order, Guid OrderId, IEntityDefinitionGrain Customer, Guid CustomerId)>
        CreateOrderAndCustomerAsync(TestCluster cluster, Guid tenantId)
    {
        var (order, orderId) = await CreateEntityInTenantAsync(cluster, tenantId, "Order");
        var (customer, customerId) = await CreateEntityInTenantAsync(cluster, tenantId, "Customer");
        return (order, orderId, customer, customerId);
    }

    public static async Task<(IEntityDefinitionGrain Order, Guid OrderId, IEntityDefinitionGrain Customer, Guid CustomerId)>
        CreateLinkedOrderAndCustomerAsync(TestCluster cluster, Guid tenantId)
    {
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(cluster, tenantId);
        await Gate(cluster, tenantId).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
        return (order, orderId, customer, customerId);
    }

    public static async Task<(IEntityDefinitionGrain Order, Guid OrderId, IEntityDefinitionGrain Customer, Guid CustomerId)>
        SeedHalfAppliedAddAsync(TestCluster cluster, Guid tenantId)
    {
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(cluster, tenantId);
        var relId = Guid.CreateVersion7();
        var forward = BuildReference(customerId, "customer", "buyerId", "paidOrderIds", true, "Buyer", "Who pays", relId);
        var reverse = BuildReference(orderId, "order", "paidOrderIds", "buyerId", false, "Paid orders", "Orders", relId);
        await customer.ApplyAddReferenceAsync(reverse);
        PendingStoreSpy.Seed(tenantId, BuildApplyingAdd(tenantId, orderId, customerId, forward, reverse));
        return (order, orderId, customer, customerId);
    }

    public static CreateEntityDefinitionGrainCommand OrderWithBuyerCommand(Guid customerId) =>
        EntityDefinitionGrainCommands.Create(
            displayName: "Order",
            references: [EntityReferencePairs.Parameter(customerId, "ManyToOne", "buyerId")]);

    public static void FailSourceThenTargetUndo(Guid sourceId, Guid targetId, int failures = 4)
    {
        FailingWrites.FailNext(sourceId, failures);
        FailingWrites.OnWrite(sourceId, FailTargetUndo);

        void FailTargetUndo() => FailingWrites.FailNext(targetId, failures);
    }

    public static CreateEntityDefinitionGrainCommand LinkCommand(Guid firstId, Guid secondId) =>
        EntityDefinitionGrainCommands.Create(
            displayName: "Order product",
            references:
            [
                EntityReferencePairs.Parameter(firstId, "ManyToOne", "order"),
                EntityReferencePairs.Parameter(secondId, "ManyToOne", "product")
            ]);

    public static async Task AssertOriginalTextsAsync(IEntityDefinitionGrain order, IEntityDefinitionGrain customer)
    {
        var forward = await SideInAsync(order, "buyerId");
        forward.Name.ShouldBe("Buyer");
        forward.Description.ShouldBe("Who pays");
        var reverse = await SideInAsync(customer, "paidOrderIds");
        reverse.Name.ShouldBe("Paid orders");
        reverse.Description.ShouldBe("Orders to pay");
    }

    public static async Task AssertUpdatedTextsAsync(IEntityDefinitionGrain order, IEntityDefinitionGrain customer)
    {
        var forward = await SideInAsync(order, "buyerId");
        forward.Name.ShouldBe("Payer");
        forward.Description.ShouldBe("Pays the bill");
        var reverse = await SideInAsync(customer, "paidOrderIds");
        reverse.Name.ShouldBe("Bills");
        reverse.Description.ShouldBe("Bills to pay");
    }

    public static UpdateEntityReferenceGrainCommand UpdateBuyer(long eTag) => Update(eTag, "buyerId");

    public static async Task FillReferencesAsync(IEntityDefinitionGrain grain, Guid targetId, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var result = await grain.ApplyAddReferenceAsync(BuildReference(
                targetId, "customer", $"ref{i}", $"rev{i}", true, $"Ref {i}"));
            result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        }
    }

    private static async Task PollUntilAsync(Func<Task<bool>> conditionAsync, DateTime deadline)
    {
        if (await conditionAsync())
        {
            return;
        }

        if (DateTime.UtcNow >= deadline)
        {
            throw new TimeoutException("Timed out waiting for background relationship recovery.");
        }

        await Task.Delay(50);
        await PollUntilAsync(conditionAsync, deadline);
    }

    private static PendingRelationshipStep Step(Guid entityId, EntityReferenceGrainDto after) =>
        new() { Kind = PendingStepKind.AddReference, EntityId = entityId, After = after };
}