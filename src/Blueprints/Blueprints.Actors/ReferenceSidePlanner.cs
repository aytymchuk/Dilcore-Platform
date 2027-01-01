using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

/// <summary>Pure validation and naming for one side of a relationship without mutating any grain.</summary>
internal static class ReferenceSidePlanner
{
    public static (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Dto) PlanSide(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command)
    {
        if (context.References.Count >= EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return (CapacityExceededResult(), null);
        }

        var (schemaNameError, schemaName) = ReferenceSchemaNameRules.Resolve(context, command);
        if (schemaNameError is { })
        {
            return (schemaNameError, null);
        }

        return CreateNamedReferenceDto(context, schemaName!, command);
    }

    public static EntityDefinitionGrainResult CapacityExceededResult() =>
        EntityDefinitionGrainResult.Validation(
            $"Entity definition cannot have more than {EntityDefinitionLimits.MaxReferencesPerEntity} relationships.");

    public static EntityDefinitionGrainResult NameTakenResult(string entityDisplayName, string name) =>
        EntityDefinitionGrainResult.NameTaken(
            $"A relationship named '{name.Trim()}' already exists on entity '{entityDisplayName}'.");

    public static EntityDefinitionGrainResult MapRemoteReverseRefusal(EntityDefinitionGrainResult refusal)
    {
        var related = refusal.AsRelated();
        if (related.IsAboutRelatedSide)
        {
            return related;
        }

        return EntityDefinitionGrainResult.Validation(refusal.ErrorMessage ?? "Failed to add reverse reference.");
    }

    public static EntityDefinitionGrainResult DescribeReverseFailure(Guid targetId, EntityDefinitionGrainResult result)
    {
        var related = result.AsRelated();
        var saysWhose = related.NamesHolder || related.ErrorCode == EntityDefinitionGrainResult.RelatedNameTakenCode;
        if (saysWhose)
        {
            return related;
        }

        return PrefixReverseFailure(targetId, result, related);
    }

    public static AddEntityReferenceGrainCommand ToReverseCommand(
        EntityReferenceGrainDto forward,
        string sourceSchemaName,
        string sourceDisplayName,
        Guid sourceEntityId,
        RequestedSide requested,
        ReferenceChain chain)
    {
        var reverse = forward.ToReverseCommand(sourceSchemaName, sourceEntityId).With(requested, sourceDisplayName);
        return reverse with { Chain = chain };
    }

    private static EntityDefinitionGrainResult PrefixReverseFailure(
        Guid targetId,
        EntityDefinitionGrainResult original,
        EntityDefinitionGrainResult related)
    {
        var message = $"'{targetId}': {original.ErrorMessage ?? "Failed to add reverse reference."}";
        if (related.IsAboutRelatedSide)
        {
            return related with { ErrorMessage = message };
        }

        return EntityDefinitionGrainResult.Validation(message);
    }

    private static (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Dto) CreateNamedReferenceDto(
        ReferencePlanContext context,
        string schemaName,
        AddEntityReferenceGrainCommand command)
    {
        var (nameError, name) = ResolveReferenceName(context, command);
        var refusal = nameError
            ?? ReferenceSchemaNameRules.FindHolder(context, command, schemaName, DescribeSubject(context, command));
        if (refusal is { })
        {
            return (refusal, null);
        }

        var reference = EntityReferenceCommandExtensions.ToEntityReferenceGrainDto(schemaName, command);
        return (null, reference with { Name = name });
    }

    private static (EntityDefinitionGrainResult? Error, string? Name) ResolveReferenceName(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command)
    {
        if (command.Name is { } requested)
        {
            return CheckRequestedName(context, requested, command);
        }

        var suggested = command.RelatedEntityDisplayName ?? command.RelatedEntitySchemaName;
        return (null, context.References.FindFreeName(suggested, command.Chain));
    }

    private static (EntityDefinitionGrainResult? Error, string? Name) CheckRequestedName(
        ReferencePlanContext context,
        string requested,
        AddEntityReferenceGrainCommand command)
    {
        if (context.References.CountNamed(requested) > 0)
        {
            return (NameTakenResult(context.DisplayName, requested), null);
        }

        if (command.Chain.FindByName(requested) is { } holder)
        {
            return (ReferenceChainRefusals.Name(holder, DescribeSubject(context, command)), null);
        }

        return (null, requested);
    }

    private static string DescribeSubject(ReferencePlanContext context, AddEntityReferenceGrainCommand command)
    {
        var isOtherEntity = command.SkipReverseReference && command.RelatedEntityDefinitionId != context.Id;
        return isOtherEntity ? $"\"{context.DisplayName}\"" : ReferenceChainRefusals.ThisEntity;
    }
}