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

        var plan = RelationshipAddPlanner.Plan(source, target, command);
        return await StartPlannedSagaAsync(PendingStepKind.AddReference, source.Id, plan);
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
        return await StartPlannedSagaAsync(PendingStepKind.UpdateReference, source.Id, plan);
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

    private Task<EntityDefinitionGrainResult> ExecuteCrossEntityRemoveAsync(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart,
        RemoveEntityReferenceGrainCommand command)
    {
        var plan = PlannedRelationshipChange.Succeeded(
        [
            new PendingRelationshipStep { Kind = PendingStepKind.RemoveReference, EntityId = target.Id, Before = counterpart, KeepNameFree = false },
            new PendingRelationshipStep { Kind = PendingStepKind.RemoveReference, EntityId = source.Id, Before = side, KeepNameFree = command.KeepsNameFree }
        ]);
        return StartPlannedSagaAsync(PendingStepKind.RemoveReference, source.Id, plan);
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
        return await StartPlannedSagaAsync(PendingStepKind.CreateEntity, entityId, plan);
    }

    private Task<EntityDefinitionGrainResult> StartPlannedSagaAsync(
        PendingStepKind kind,
        Guid sourceEntityId,
        PlannedRelationshipChange plan)
    {
        if (plan.Error is { })
        {
            return Task.FromResult(plan.Error);
        }

        var pending = BuildPendingChange(kind, sourceEntityId, plan.Steps);
        return StartAndExecuteSagaAsync(pending);
    }

    private async Task<Dictionary<Guid, EntityDefinitionGrainDto>> LoadExternalTargetsAsync(
        Guid entityId,
        EntityReferenceGrainParameter[] references)
    {
        var targets = new Dictionary<Guid, EntityDefinitionGrainDto>();
        foreach (var targetId in GetExternalTargetIds(entityId, references))
        {
            await LoadTargetAsync(targetId, targets);
        }

        return targets;
    }

    private static Guid[] GetExternalTargetIds(Guid entityId, EntityReferenceGrainParameter[] references)
    {
        return references
            .Where(IsExternal)
            .Select(GetTargetId)
            .Distinct()
            .ToArray();

        bool IsExternal(EntityReferenceGrainParameter reference) =>
            reference.RelatedEntityDefinitionId != entityId;

        static Guid GetTargetId(EntityReferenceGrainParameter reference) =>
            reference.RelatedEntityDefinitionId;
    }

    private async Task LoadTargetAsync(Guid targetId, Dictionary<Guid, EntityDefinitionGrainDto> targets)
    {
        var dto = await Entity(targetId).GetAsync();
        if (dto is { })
        {
            targets[targetId] = dto;
        }
    }

    private PendingRelationshipChange BuildPendingChange(
        PendingStepKind kind,
        Guid sourceEntityId,
        List<PendingRelationshipStep> steps)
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