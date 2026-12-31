using Dilcore.Blueprints.Domain.Entities;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;

namespace Dilcore.Blueprints.Actors;

public partial class EntityRelationshipGrain
{
    private async Task<EntityDefinitionGrainResult> PlanAndExecuteAddAsync(
        Guid entityId,
        AddEntityReferenceGrainCommand command)
    {
        var source = await Entity(entityId).GetAsync();
        if (source is null)
        {
            return MissingEntity(entityId);
        }

        var target = await Entity(command.RelatedEntityDefinitionId).GetAsync();
        if (target is null)
        {
            return EntityDefinitionGrainResult.Validation(
                $"Entity definition '{command.RelatedEntityDefinitionId}' does not exist.");
        }

        return await ExecutePlannedAddAsync(source, target, command);
    }

    private async Task<EntityDefinitionGrainResult> ExecutePlannedAddAsync(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        AddEntityReferenceGrainCommand command)
    {
        var plan = RelationshipAddPlanner.Plan(source, target, command);
        if (plan.Error is { })
        {
            return plan.Error;
        }

        var steps = new List<PendingRelationshipStep>
        {
            new() { EntityId = target.Id, After = plan.Reverse, KeepNameFreeOnUndo = true },
            new() { EntityId = source.Id, After = plan.Forward, KeepNameFreeOnUndo = true }
        };
        var pending = BuildPendingChange(PendingChangeKind.Add, source.Id, steps);
        return await StartAndExecuteSagaAsync(pending);
    }

    private async Task<EntityDefinitionGrainResult> PlanAndExecuteUpdateAsync(
        Guid entityId,
        UpdateEntityReferenceGrainCommand command)
    {
        var source = await Entity(entityId).GetAsync();
        if (source is null)
        {
            return MissingEntity(entityId);
        }

        var sideIndex = source.References.FindIndexBySchemaName(command.SchemaName);
        if (sideIndex >= 0 && source.References[sideIndex].RelatedEntityDefinitionId == entityId)
        {
            return await Entity(entityId).UpdateReferenceAsync(command);
        }

        return await PlanExternalUpdateAsync(source, sideIndex, command);
    }

    private async Task<EntityDefinitionGrainResult> PlanExternalUpdateAsync(
        EntityDefinitionGrainDto source,
        int sideIndex,
        UpdateEntityReferenceGrainCommand command)
    {
        var target = sideIndex >= 0
            ? await Entity(source.References[sideIndex].RelatedEntityDefinitionId).GetAsync()
            : null;
        var plan = RelationshipUpdatePlanner.Plan(source, target, command);
        if (plan.Error is { })
        {
            return plan.Error;
        }

        return await ExecutePlannedUpdateAsync(source, target!, plan);
    }

    private Task<EntityDefinitionGrainResult> ExecutePlannedUpdateAsync(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        PlannedRelationshipUpdate plan)
    {
        var steps = new List<PendingRelationshipStep>
        {
            new() { EntityId = target.Id, Before = plan.BeforeTarget, After = plan.AfterTarget },
            new() { EntityId = source.Id, Before = plan.BeforeSource, After = plan.AfterSource }
        };
        var pending = BuildPendingChange(PendingChangeKind.Update, source.Id, steps);
        return StartAndExecuteSagaAsync(pending);
    }

    private async Task<EntityDefinitionGrainResult> PlanAndExecuteRemoveAsync(
        Guid entityId,
        RemoveEntityReferenceGrainCommand command)
    {
        var source = await Entity(entityId).GetAsync();
        if (source is null)
        {
            return MissingEntity(entityId);
        }

        var sideIndex = source.References.FindIndexBySchemaName(command.SchemaName);
        if (sideIndex < 0)
        {
            return EntityDefinitionGrainResult.NotFound(
                $"Reference with schema name '{command.SchemaName}' does not exist on this entity.");
        }

        return await ExecuteRemoveForSideAsync(source, source.References[sideIndex], command);
    }

    private async Task<EntityDefinitionGrainResult> ExecuteRemoveForSideAsync(
        EntityDefinitionGrainDto source,
        EntityReferenceGrainDto side,
        RemoveEntityReferenceGrainCommand command)
    {
        var isSingleEntity = command.SkipReverseReference || side.RelatedEntityDefinitionId == source.Id;
        if (isSingleEntity)
        {
            return await Entity(source.Id).RemoveReferenceAsync(command);
        }

        var target = await Entity(side.RelatedEntityDefinitionId).GetAsync();
        var counterpart = target?.References.FindCounterpart(side, source.Id, source.SchemaName);
        if (counterpart is null)
        {
            return await Entity(source.Id).ApplyRemoveReferenceAsync(side.SchemaName, command.KeepsNameFree);
        }

        return await ExecuteCrossEntityRemoveAsync(source, target!, side, counterpart, command);
    }

    private async Task<EntityDefinitionGrainResult> ExecuteCrossEntityRemoveAsync(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart,
        RemoveEntityReferenceGrainCommand command)
    {
        var steps = new List<PendingRelationshipStep>
        {
            new() { EntityId = target.Id, Before = counterpart, KeepNameFreeOnUndo = false },
            new() { EntityId = source.Id, Before = side, KeepNameFreeOnUndo = command.KeepsNameFree }
        };
        var pending = BuildPendingChange(PendingChangeKind.Remove, source.Id, steps, removedReference: side);
        return await StartAndExecuteSagaAsync(pending);
    }

    private async Task<EntityDefinitionGrainResult> PlanAndExecuteCreateEntityAsync(
        Guid entityId,
        CreateEntityDefinitionGrainCommand command)
    {
        var existing = await Entity(entityId).GetAsync();
        if (existing is { })
        {
            return EntityDefinitionGrainResult.AlreadyExists($"Entity definition '{entityId}' already exists.");
        }

        var targets = await LoadExternalTargetsAsync(entityId, command.References);
        var plan = RelationshipCreatePlanner.Plan(entityId, command, targets, _timeProvider.GetUtcNow().UtcDateTime);
        if (plan.Error is { })
        {
            return plan.Error;
        }

        var pending = BuildPendingChange(PendingChangeKind.CreateEntity, entityId, plan.Steps, entityToCreate: plan.Entity);
        return await StartAndExecuteSagaAsync(pending);
    }

    private async Task<Dictionary<Guid, EntityDefinitionGrainDto>> LoadExternalTargetsAsync(
        Guid entityId,
        EntityReferenceGrainParameter[] references)
    {
        var targetIds = references
            .Where(IsExternal)
            .Select(GetTargetId)
            .Distinct()
            .ToArray();
        var targets = new Dictionary<Guid, EntityDefinitionGrainDto>();
        await LoadTargetAtIndexAsync(targetIds, 0, targets);
        return targets;

        bool IsExternal(EntityReferenceGrainParameter reference) =>
            reference.RelatedEntityDefinitionId != entityId;

        static Guid GetTargetId(EntityReferenceGrainParameter reference) =>
            reference.RelatedEntityDefinitionId;
    }

    private async Task LoadTargetAtIndexAsync(
        Guid[] targetIds,
        int index,
        Dictionary<Guid, EntityDefinitionGrainDto> targets)
    {
        if (index >= targetIds.Length)
        {
            return;
        }

        var targetId = targetIds[index];
        var dto = await Entity(targetId).GetAsync();
        if (dto is { })
        {
            targets[targetId] = dto;
        }

        await LoadTargetAtIndexAsync(targetIds, index + 1, targets);
    }

    private PendingRelationshipChange BuildPendingChange(
        PendingChangeKind kind, Guid sourceEntityId, List<PendingRelationshipStep> steps,
        PlannedEntityDefinitionGrainDto? entityToCreate = null, EntityReferenceGrainDto? removedReference = null)
    {
        var (tenantId, tenantName, storageIdentifier) = CaptureTenantContext();
        return new PendingRelationshipChange
        {
            ChangeId = Guid.CreateVersion7(),
            TenantId = tenantId,
            TenantName = tenantName,
            TenantStorageIdentifier = storageIdentifier,
            Kind = kind,
            Phase = PendingChangePhase.Applying,
            SourceEntityId = sourceEntityId,
            Steps = steps,
            EntityToCreate = entityToCreate,
            RemovedReference = removedReference,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };
    }

    private (Guid TenantId, string? TenantName, string? StorageIdentifier) CaptureTenantContext()
    {
        var tenantId = TenantGrainKey.ParseTenantId(this.GetPrimaryKeyString());
        var current = ResolveCurrentTenantContext();
        return (tenantId, current?.Name, current?.StorageIdentifier);
    }

    private ITenantContext? ResolveCurrentTenantContext()
    {
        if (_tenantContextResolver is { } resolver && resolver.TryResolve(out var resolved))
        {
            return resolved;
        }

        return OrleansTenantContextAccessor.GetTenantContext();
    }

    private static EntityDefinitionGrainResult MissingEntity(Guid entityId) =>
        EntityDefinitionGrainResult.NotFound($"Entity definition '{entityId}' does not exist.");
}