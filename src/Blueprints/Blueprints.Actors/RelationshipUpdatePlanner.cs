using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

/// <summary>Validates and plans text updates on both sides of a cross-entity relationship without mutating any grain.</summary>
internal static class RelationshipUpdatePlanner
{
    private const string MissingSideMessage = "The other side of this relationship is missing.";

    public static PlannedRelationshipChange Plan(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto? target,
        UpdateEntityReferenceGrainCommand command)
    {
        var isStale = command.ETag != source.ETag;
        if (isStale)
        {
            return PlannedRelationshipChange.Failed(EntityDefinitionGrainResult.ETagMismatch(
                $"ETag mismatch for entity definition '{source.Id}'. Expected {source.ETag}, got {command.ETag}."));
        }

        return PlanMatchedSide(source, target, command);
    }

    private static PlannedRelationshipChange PlanMatchedSide(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto? target,
        UpdateEntityReferenceGrainCommand command)
    {
        var index = source.References.FindIndexBySchemaName(command.SchemaName);
        if (index < 0)
        {
            return PlannedRelationshipChange.Failed(EntityDefinitionGrainResult.NotFound(
                $"Reference with schema name '{command.SchemaName}' does not exist on this entity."));
        }

        return PlanWithCounterpart(source, target, source.References[index], command);
    }

    private static PlannedRelationshipChange PlanWithCounterpart(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto? target,
        EntityReferenceGrainDto side,
        UpdateEntityReferenceGrainCommand command)
    {
        var counterpart = target?.References.FindCounterpart(side, source.Id, source.SchemaName);
        if (target is null || counterpart is null)
        {
            return PlannedRelationshipChange.Failed(EntityDefinitionGrainResult.Validation(MissingSideMessage));
        }

        return ValidateAndBuildPlan(source, target, side, counterpart, command);
    }

    private static PlannedRelationshipChange ValidateAndBuildPlan(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart,
        UpdateEntityReferenceGrainCommand command)
    {
        var afterSource = side with { Name = command.Name, Description = command.Description };
        var afterTarget = counterpart with { Name = command.ReverseName, Description = command.ReverseDescription };

        if (FindRefusal(source, target, side, afterSource, counterpart, afterTarget, command) is { } refusal)
        {
            return PlannedRelationshipChange.Failed(refusal);
        }

        return BuildUpdateSteps(source.Id, target.Id, side, afterSource, counterpart, afterTarget);
    }

    private static PlannedRelationshipChange BuildUpdateSteps(
        Guid sourceId, Guid targetId,
        EntityReferenceGrainDto side, EntityReferenceGrainDto afterSource,
        EntityReferenceGrainDto counterpart, EntityReferenceGrainDto afterTarget) =>
        PlannedRelationshipChange.Succeeded(
        [
            new PendingRelationshipStep { Kind = PendingStepKind.UpdateReference, EntityId = targetId, Before = counterpart, After = afterTarget },
            new PendingRelationshipStep { Kind = PendingStepKind.UpdateReference, EntityId = sourceId, Before = side, After = afterSource }
        ]);

    private static EntityDefinitionGrainResult? FindRefusal(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto afterSource,
        EntityReferenceGrainDto counterpart,
        EntityReferenceGrainDto afterTarget,
        UpdateEntityReferenceGrainCommand command)
    {
        if (ReferenceRenameValidator.FindRenameClash(source.References, (side, afterSource)) is { } sourceClash)
        {
            return ReferenceSidePlanner.NameTakenResult(source.DisplayName, sourceClash.Name!);
        }

        return FindChainOrTargetRefusal(source, target, side, afterSource, counterpart, afterTarget, command);
    }

    private static EntityDefinitionGrainResult? FindChainOrTargetRefusal(
        EntityDefinitionGrainDto source, EntityDefinitionGrainDto target,
        EntityReferenceGrainDto side, EntityReferenceGrainDto afterSource,
        EntityReferenceGrainDto counterpart, EntityReferenceGrainDto afterTarget,
        UpdateEntityReferenceGrainCommand command)
    {
        var chainRefusal = FindChainRefusal(source, target, side, afterSource, counterpart, afterTarget, command);
        if (chainRefusal is { })
        {
            return chainRefusal;
        }

        return FindTargetRenameClash(target, counterpart, afterTarget);
    }

    private static EntityDefinitionGrainResult? FindTargetRenameClash(
        EntityDefinitionGrainDto target,
        EntityReferenceGrainDto counterpart,
        EntityReferenceGrainDto afterTarget)
    {
        if (ReferenceRenameValidator.FindRenameClash(target.References, (counterpart, afterTarget)) is { } targetClash)
        {
            return ReferenceSidePlanner.NameTakenResult(target.DisplayName, targetClash.Name!).AsRelated();
        }

        return null;
    }

    private static EntityDefinitionGrainResult? FindChainRefusal(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto afterSource,
        EntityReferenceGrainDto counterpart,
        EntityReferenceGrainDto afterTarget,
        UpdateEntityReferenceGrainCommand command)
    {
        var chain = command.Chain
            .Without(target.Id, counterpart.SchemaName)
            .Including(target.Id, target.DisplayName, afterTarget);
        var relatedChain = command.RelatedChain
            .Without(source.Id, side.SchemaName)
            .Including(source.Id, source.DisplayName, afterSource);
        var relatedSubject = $"\"{target.DisplayName}\"";

        return ReferenceRenameValidator.FindChangedNameHolder(chain, side, command.Name, ReferenceChainRefusals.ThisEntity)
            ?? ReferenceRenameValidator.FindChangedNameHolder(relatedChain, counterpart, command.ReverseName, relatedSubject)?.AsRelated();
    }
}