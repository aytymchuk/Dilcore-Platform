using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

/// <summary>Validates and plans an entity creation with external references without mutating any grain.</summary>
internal static class RelationshipCreatePlanner
{
    public static PlannedRelationshipCreate Plan(
        Guid entityId,
        CreateEntityDefinitionGrainCommand command,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        DateTime createdAtUtc)
    {
        try
        {
            return PlanValidated(entityId, command, targets, createdAtUtc);
        }
        catch (ArgumentException ex)
        {
            var error = EntityDefinitionGrainResult.Validation(ex.Message, (ex as FieldSchemaNameException)?.Path);
            return PlannedRelationshipCreate.Failed(error);
        }
    }

    private static PlannedRelationshipCreate PlanValidated(
        Guid entityId,
        CreateEntityDefinitionGrainCommand command,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        DateTime createdAtUtc)
    {
        var fields = FieldSchemaProcessor.GenerateSchemaNames(command.Fields);
        var (schemaError, entitySchemaName) = ResolveCreateSchemaName(command);
        if (schemaError is { })
        {
            return PlannedRelationshipCreate.Failed(schemaError);
        }

        if (ValidateCreateFields(fields, command.TakenFieldNames) is { } fieldError)
        {
            return PlannedRelationshipCreate.Failed(fieldError);
        }

        return PlanReferences(entityId, entitySchemaName!, fields, command, targets, createdAtUtc);
    }

    internal static (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveCreateSchemaName(
        CreateEntityDefinitionGrainCommand command)
    {
        var resolved = SchemaNameGenerator.SafeResolve(command.SchemaName, command.DisplayName);
        if (resolved.IsFailed)
        {
            return (EntityDefinitionGrainResult.Validation(resolved.Errors[0].Message), null);
        }

        return ValidateResolvedCreateSchemaName(resolved.Value);
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) ValidateResolvedCreateSchemaName(
        string entitySchemaName)
    {
        var isInvalid = SchemaNameGenerator.IsValid(entitySchemaName) == false;
        if (isInvalid)
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Schema name '{entitySchemaName}' is not valid. Entity schema names must be camelCase starting with a lowercase letter and cannot use reserved names."), null);
        }

        return (null, entitySchemaName);
    }

    internal static EntityDefinitionGrainResult? ValidateCreateFields(
        List<FieldDefinitionGrainDto> fields,
        IReadOnlyList<TakenFieldName> taken)
    {
        var fieldError = EntityDefinitionValidator.ValidateFields(fields)
            ?? FieldSchemaProcessor.ValidateSchemaNames(fields)
            ?? TakenFieldNameRules.FindTaken(fields, [], taken);

        return fieldError is null
            ? null
            : EntityDefinitionGrainResult.Validation(fieldError.Message, fieldError.Path);
    }

    private static PlannedRelationshipCreate PlanReferences(
        Guid entityId,
        string entitySchemaName,
        List<FieldDefinitionGrainDto> fields,
        CreateEntityDefinitionGrainCommand command,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        DateTime createdAtUtc)
    {
        var sourceContext = new ReferencePlanContext(entityId, entitySchemaName, command.DisplayName, [], []);
        var externalForwards = new List<PendingForwardReference>();
        var forwardError = PlanForwardReferences(sourceContext, command.References, targets, externalForwards);
        if (forwardError is { })
        {
            return PlannedRelationshipCreate.Failed(forwardError);
        }

        return PlanReverseReferences(sourceContext, fields, command, targets, externalForwards, createdAtUtc);
    }

    private static EntityDefinitionGrainResult? PlanForwardReferences(
        ReferencePlanContext sourceContext,
        EntityReferenceGrainParameter[] references,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        List<PendingForwardReference> externalForwards) =>
        PlanForwardReferenceAtIndex(sourceContext, references, targets, externalForwards, 0);

    private static EntityDefinitionGrainResult? PlanForwardReferenceAtIndex(
        ReferencePlanContext sourceContext,
        EntityReferenceGrainParameter[] references,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        List<PendingForwardReference> externalForwards,
        int index)
    {
        if (index >= references.Length)
        {
            return null;
        }

        var error = PlanSingleForwardReference(sourceContext, references[index], index, targets, externalForwards);
        if (error is { })
        {
            return error.AtReference(index);
        }

        return PlanForwardReferenceAtIndex(sourceContext, references, targets, externalForwards, index + 1);
    }

    private static EntityDefinitionGrainResult? PlanSingleForwardReference(
        ReferencePlanContext sourceContext,
        EntityReferenceGrainParameter parameter,
        int parameterIndex,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        List<PendingForwardReference> externalForwards)
    {
        if (parameter.RelatedEntityDefinitionId == sourceContext.Id)
        {
            return PlanSelfReference(sourceContext, parameter);
        }

        return PlanExternalForwardReference(sourceContext, parameter, parameterIndex, targets, externalForwards);
    }

    private static EntityDefinitionGrainResult? PlanSelfReference(
        ReferencePlanContext sourceContext,
        EntityReferenceGrainParameter parameter)
    {
        if (sourceContext.References.Count + 2 > EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return ReferenceSidePlanner.CapacityExceededResult();
        }

        var addCommand = parameter.ToAddReferenceCommand(sourceContext.SchemaName).AsDeclaringSide() with
        {
            RelatedEntityDisplayName = sourceContext.DisplayName
        };
        return StageSelfReferencePair(sourceContext, addCommand);
    }

    private static EntityDefinitionGrainResult? StageSelfReferencePair(
        ReferencePlanContext sourceContext,
        AddEntityReferenceGrainCommand addCommand)
    {
        var (forwardError, forward) = ReferenceSidePlanner.PlanSide(sourceContext, addCommand);
        if (forwardError is { } || forward is null)
        {
            return forwardError ?? EntityDefinitionGrainResult.Validation("Failed to create reference.");
        }

        sourceContext.References.Add(forward);
        return StageSelfCounterpart(sourceContext, forward, addCommand);
    }

    private static EntityDefinitionGrainResult? StageSelfCounterpart(
        ReferencePlanContext sourceContext,
        EntityReferenceGrainDto forward,
        AddEntityReferenceGrainCommand addCommand)
    {
        var reverseCommand = ReferenceSidePlanner.ToReverseCommand(
            forward, sourceContext.SchemaName, sourceContext.DisplayName, sourceContext.Id, addCommand.ReverseSide(), addCommand.Chain);
        var (reverseError, reverse) = ReferenceSidePlanner.PlanSide(sourceContext, reverseCommand);
        var forwardIndex = sourceContext.References.IndexOf(forward);
        if (reverseError is { } || reverse is null)
        {
            sourceContext.References.RemoveAt(forwardIndex);
            return (reverseError ?? EntityDefinitionGrainResult.Validation("Failed to create reference.")).AsRelated();
        }

        sourceContext.References[forwardIndex] = forward with { ReverseSchemaName = reverse.SchemaName };
        sourceContext.References.Add(reverse);
        return null;
    }

    private static EntityDefinitionGrainResult? PlanExternalForwardReference(
        ReferencePlanContext sourceContext,
        EntityReferenceGrainParameter parameter,
        int parameterIndex,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        List<PendingForwardReference> externalForwards)
    {
        if (targets.TryGetValue(parameter.RelatedEntityDefinitionId, out var target) == false)
        {
            return EntityDefinitionGrainResult.Validation(
                $"Referenced entity definition '{parameter.RelatedEntityDefinitionId}' does not exist.");
        }

        var addCommand = parameter.ToAddReferenceCommand(target.SchemaName).AsDeclaringSide() with
        {
            RelatedEntityDisplayName = target.DisplayName
        };
        return StageExternalForward(sourceContext, addCommand, parameterIndex, parameter, externalForwards);
    }

    private static EntityDefinitionGrainResult? StageExternalForward(
        ReferencePlanContext sourceContext,
        AddEntityReferenceGrainCommand addCommand,
        int parameterIndex,
        EntityReferenceGrainParameter parameter,
        List<PendingForwardReference> externalForwards)
    {
        var (error, forward) = ReferenceSidePlanner.PlanSide(sourceContext, addCommand);
        if (error is { } || forward is null)
        {
            return error ?? EntityDefinitionGrainResult.Validation("Failed to create reference.");
        }

        externalForwards.Add(new PendingForwardReference(parameterIndex, sourceContext.References.Count, parameter));
        sourceContext.References.Add(forward);
        return null;
    }

    private static PlannedRelationshipCreate PlanReverseReferences(
        ReferencePlanContext sourceContext, List<FieldDefinitionGrainDto> fields,
        CreateEntityDefinitionGrainCommand command, IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        List<PendingForwardReference> externalForwards, DateTime createdAtUtc)
    {
        var steps = new List<PendingRelationshipStep>();
        var reverseError = StageReverseReferenceAtIndex(
            sourceContext, targets, [], [], externalForwards, steps, 0);
        if (reverseError is { })
        {
            return PlannedRelationshipCreate.Failed(reverseError);
        }

        steps.Add(BuildCreateEntityStep(sourceContext, fields, command, createdAtUtc));
        return PlannedRelationshipCreate.Succeeded(steps);
    }

    private static PendingRelationshipStep BuildCreateEntityStep(
        ReferencePlanContext sourceContext,
        List<FieldDefinitionGrainDto> fields,
        CreateEntityDefinitionGrainCommand command,
        DateTime createdAtUtc) =>
        new()
        {
            Kind = PendingStepKind.CreateEntity,
            EntityId = sourceContext.Id,
            EntityToCreate = BuildPlannedEntity(sourceContext, fields, command, createdAtUtc)
        };

    private static EntityDefinitionGrainResult? StageReverseReferenceAtIndex(
        ReferencePlanContext sourceContext, IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        Dictionary<Guid, ReferencePlanContext> targetContexts, List<CreatedReverseSide> createdSides,
        List<PendingForwardReference> externalForwards, List<PendingRelationshipStep> steps, int index)
    {
        if (index >= externalForwards.Count)
        {
            return null;
        }

        var item = externalForwards[index];
        var error = StageSingleReverseReference(sourceContext, targets, targetContexts, createdSides, item, steps);
        if (error is { })
        {
            return error.AtReference(item.ParameterIndex);
        }

        return StageReverseReferenceAtIndex(
            sourceContext, targets, targetContexts, createdSides, externalForwards, steps, index + 1);
    }

    private static EntityDefinitionGrainResult? StageSingleReverseReference(
        ReferencePlanContext sourceContext,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        Dictionary<Guid, ReferencePlanContext> targetContexts,
        List<CreatedReverseSide> createdSides,
        PendingForwardReference item,
        List<PendingRelationshipStep> steps)
    {
        var targetId = item.Parameter.RelatedEntityDefinitionId;
        var targetContext = GetOrCreateTargetContext(targetContexts, targets, targetId);
        var forward = sourceContext.References[item.SourceReferenceIndex];
        var chain = ChainOfCreatedReverse(item.Parameter, sourceContext, createdSides);
        var reverseCommand = ReferenceSidePlanner.ToReverseCommand(
            forward, sourceContext.SchemaName, sourceContext.DisplayName, sourceContext.Id, item.Parameter.ReverseSide(), chain);

        return ApplyPlannedReverse(sourceContext, targetContext, createdSides, item, reverseCommand, steps);
    }

    private static EntityDefinitionGrainResult? ApplyPlannedReverse(
        ReferencePlanContext sourceContext, ReferencePlanContext targetContext,
        List<CreatedReverseSide> createdSides, PendingForwardReference item,
        AddEntityReferenceGrainCommand reverseCommand, List<PendingRelationshipStep> steps)
    {
        var (error, reverse) = ReferenceSidePlanner.PlanSide(targetContext, reverseCommand);
        if (error is { } || reverse is null)
        {
            var refusal = error ?? EntityDefinitionGrainResult.Validation("Failed to add reverse reference.");
            return ReferenceSidePlanner.DescribeReverseFailure(targetContext.Id, refusal);
        }

        RecordPlannedReverse(sourceContext, targetContext, createdSides, item, reverse, steps);
        return null;
    }

    private static void RecordPlannedReverse(
        ReferencePlanContext sourceContext, ReferencePlanContext targetContext,
        List<CreatedReverseSide> createdSides, PendingForwardReference item,
        EntityReferenceGrainDto reverse, List<PendingRelationshipStep> steps)
    {
        targetContext.References.Add(reverse);
        createdSides.Add(new CreatedReverseSide(targetContext.Id, targetContext.DisplayName, reverse));
        var forward = sourceContext.References[item.SourceReferenceIndex];
        sourceContext.References[item.SourceReferenceIndex] = forward with { ReverseSchemaName = reverse.SchemaName };
        steps.Add(new PendingRelationshipStep
        {
            Kind = PendingStepKind.AddReference,
            EntityId = targetContext.Id,
            After = reverse
        });
    }

    private static ReferencePlanContext GetOrCreateTargetContext(
        Dictionary<Guid, ReferencePlanContext> targetContexts,
        IReadOnlyDictionary<Guid, EntityDefinitionGrainDto> targets,
        Guid targetId)
    {
        if (targetContexts.TryGetValue(targetId, out var existing))
        {
            return existing;
        }

        var created = ReferencePlanContext.FromDto(targets[targetId]);
        targetContexts[targetId] = created;
        return created;
    }

    private static ReferenceChain ChainOfCreatedReverse(
        EntityReferenceGrainParameter parameter,
        ReferencePlanContext sourceContext,
        List<CreatedReverseSide> createdSides)
    {
        var chain = parameter.RelatedChain;
        if (parameter.Chain.BaseIds.Contains(parameter.RelatedEntityDefinitionId))
        {
            chain = chain with { DerivedIds = [.. chain.DerivedIds, sourceContext.Id] };
        }

        var ownSides = sourceContext.References.Select(ToOwnSide);
        return ownSides.Concat(createdSides).Aggregate(chain, IncludeSide);

        CreatedReverseSide ToOwnSide(EntityReferenceGrainDto side) =>
            new(sourceContext.Id, sourceContext.DisplayName, side);

        static ReferenceChain IncludeSide(ReferenceChain current, CreatedReverseSide side) =>
            current.Including(side.OwnerId, side.OwnerDisplayName, side.Side);
    }

    private static PlannedEntityDefinitionGrainDto BuildPlannedEntity(
        ReferencePlanContext sourceContext,
        List<FieldDefinitionGrainDto> fields,
        CreateEntityDefinitionGrainCommand command,
        DateTime createdAtUtc) =>
        new()
        {
            Id = sourceContext.Id,
            SchemaName = sourceContext.SchemaName,
            DisplayName = sourceContext.DisplayName,
            Description = command.Description,
            IsAbstract = command.IsAbstract,
            ExtendsEntityId = command.ExtendsEntityId,
            Fields = fields.ToArray(),
            References = sourceContext.References.ToArray(),
            Tags = command.Tags.ToArray(),
            CreatedAtUtc = createdAtUtc
        };
}