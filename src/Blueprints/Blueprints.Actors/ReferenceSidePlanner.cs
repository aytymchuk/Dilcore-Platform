using System.Globalization;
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

        var (schemaNameError, schemaName) = ResolveReferenceSchemaName(context, command);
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
        var refusal = nameError ?? FindSchemaNameHolder(context, command);
        if (refusal is { })
        {
            return (refusal, null);
        }

        var reference = EntityReferenceCommandExtensions.ToEntityReferenceGrainDto(schemaName, command);
        return (null, reference with { Name = name });
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveReferenceSchemaName(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.SchemaName))
        {
            var generated = EntityReferenceSchemaNameExtensions.GenerateReferenceSchemaName(
                context.SchemaName,
                command.RelatedEntitySchemaName);
            return FindUniqueReferenceSchemaName(context, generated, command.Chain);
        }

        return ResolveExplicitReferenceSchemaName(context, command);
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveExplicitReferenceSchemaName(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command)
    {
        var resolved = SchemaNameGenerator.SafeResolve(command.SchemaName, command.RelatedEntitySchemaName);
        if (resolved.IsFailed)
        {
            return (EntityDefinitionGrainResult.Validation(resolved.Errors[0].Message), null);
        }

        return ResolveRequestedReferenceSchemaName(context, command, resolved.Value);
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveRequestedReferenceSchemaName(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command,
        string schemaName)
    {
        var asksForRetiredName = command.IsSchemaNameSuggested == false && context.IsRetired(schemaName);
        if (asksForRetiredName)
        {
            return (EntityDefinitionGrainResult.RetiredSchemaName(
                $"Reference schema name '{schemaName}' was used by a removed relationship and cannot be used again."), null);
        }

        return FindUniqueReferenceSchemaName(context, schemaName, command.Chain);
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) FindUniqueReferenceSchemaName(
        ReferencePlanContext context,
        string baseSchemaName,
        ReferenceChain chain)
    {
        var isInvalid = SchemaNameGenerator.IsValid(baseSchemaName) == false;
        if (isInvalid)
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Reference schema name '{baseSchemaName}' is not valid. Schema names must be camelCase starting with a lowercase letter and cannot use reserved names."), null);
        }

        if (IsSchemaNameUsed(context, baseSchemaName, chain))
        {
            return (null, FindFreeNumberedName(context, baseSchemaName, chain));
        }

        return (null, baseSchemaName);
    }

    private static string FindFreeNumberedName(
        ReferencePlanContext context,
        string baseSchemaName,
        ReferenceChain chain)
    {
        var suffix = 2;
        while (IsUnusable(context, NumberedName(baseSchemaName, suffix), chain))
        {
            suffix++;
        }

        return NumberedName(baseSchemaName, suffix);
    }

    private static bool IsUnusable(ReferencePlanContext context, string schemaName, ReferenceChain chain) =>
        SchemaNameGenerator.IsValid(schemaName) == false || IsSchemaNameUsed(context, schemaName, chain);

    private static bool IsSchemaNameUsed(ReferencePlanContext context, string schemaName, ReferenceChain chain) =>
        context.IsTaken(schemaName) || chain.FindBySchemaName(schemaName) is { };

    private static string NumberedName(string baseSchemaName, int suffix)
    {
        var number = suffix.ToString(CultureInfo.InvariantCulture);
        var room = EntityDefinitionLimits.SchemaNameMaxLength - number.Length;
        return $"{baseSchemaName[..Math.Min(baseSchemaName.Length, room)]}{number}";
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

    private static EntityDefinitionGrainResult? FindSchemaNameHolder(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command)
    {
        var isChosen = command.IsSchemaNameSuggested || string.IsNullOrWhiteSpace(command.SchemaName);
        if (isChosen)
        {
            return null;
        }

        var schemaName = SchemaNameGenerator.SafeResolve(command.SchemaName, command.RelatedEntitySchemaName).Value;
        var holder = command.Chain.FindBySchemaName(schemaName);
        return holder is null ? null : ReferenceChainRefusals.SchemaName(holder, DescribeSubject(context, command));
    }

    private static string DescribeSubject(ReferencePlanContext context, AddEntityReferenceGrainCommand command)
    {
        var isOtherEntity = command.SkipReverseReference && command.RelatedEntityDefinitionId != context.Id;
        return isOtherEntity ? $"\"{context.DisplayName}\"" : ReferenceChainRefusals.ThisEntity;
    }
}