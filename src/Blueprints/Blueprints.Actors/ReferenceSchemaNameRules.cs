using Dilcore.Blueprints.Domain;
using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

/// <summary>
/// The schema name of one relationship side. It ends as its type says. A generated one is numbered until it is
/// free, and a typed one that a field or another side has is refused.
/// </summary>
internal static class ReferenceSchemaNameRules
{
    private const int FirstNumber = 2;

    public static (EntityDefinitionGrainResult? Error, string? SchemaName) Resolve(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command)
    {
        var requested = IsBlank(command) ? command.RelatedEntitySchemaName : command.SchemaName;
        var resolved = SchemaNameGenerator.SafeResolve(requested, command.RelatedEntitySchemaName);
        if (resolved.IsFailed)
        {
            return (EntityDefinitionGrainResult.Validation(resolved.Errors[0].Message), null);
        }

        var type = Enum.Parse<EntityReferenceType>(command.ReferenceType, ignoreCase: true);
        return Check(context, command, RelationshipSchemaNames.WithSuffix(resolved.Value, type), type);
    }

    /// <summary>Who has a typed name already. A generated one has no holder, because it is numbered.</summary>
    public static EntityDefinitionGrainResult? FindHolder(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command,
        string schemaName,
        string subject)
    {
        if (IsGenerated(command))
        {
            return null;
        }

        return FindSideHolder(context, command.Chain, schemaName, subject)
            ?? FindFieldHolder(context, command.Chain, schemaName, subject);
    }

    private static bool IsBlank(AddEntityReferenceGrainCommand command) =>
        string.IsNullOrWhiteSpace(command.SchemaName);

    private static bool IsGenerated(AddEntityReferenceGrainCommand command) =>
        command.IsSchemaNameSuggested || IsBlank(command);

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) Check(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command,
        string schemaName,
        EntityReferenceType type)
    {
        var isNumberedAway = IsGenerated(command) && SchemaNameGenerator.IsReserved(schemaName);
        if (SchemaNameGenerator.IsValid(schemaName) || isNumberedAway)
        {
            return Choose(context, command, schemaName, type);
        }

        return (EntityDefinitionGrainResult.Validation(
            $"Reference schema name '{schemaName}' is not valid. Schema names must be camelCase starting with a lowercase letter and cannot use reserved names."), null);
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) Choose(
        ReferencePlanContext context,
        AddEntityReferenceGrainCommand command,
        string schemaName,
        EntityReferenceType type)
    {
        if (IsGenerated(command))
        {
            return (null, FindFree(context, command.Chain, schemaName, type));
        }

        if (context.IsRetired(schemaName))
        {
            return (EntityDefinitionGrainResult.RetiredSchemaName(
                $"Reference schema name '{schemaName}' was used by a removed relationship and cannot be used again."), null);
        }

        return (null, schemaName);
    }

    private static string FindFree(
        ReferencePlanContext context, ReferenceChain chain, string schemaName, EntityReferenceType type)
    {
        var candidate = schemaName;
        for (var number = FirstNumber; IsUsed(context, chain, candidate); number++)
        {
            candidate = RelationshipSchemaNames.Numbered(schemaName, number, type);
        }

        return candidate;
    }

    private static bool IsUsed(ReferencePlanContext context, ReferenceChain chain, string schemaName)
    {
        var isSide = context.IsTaken(schemaName) || chain.FindBySchemaName(schemaName) is { };
        var isField = context.Fields.Concat(chain.Fields).FindBySchemaName(schemaName) is { };
        return isSide || isField || SchemaNameGenerator.IsReserved(schemaName);
    }

    private static EntityDefinitionGrainResult? FindSideHolder(
        ReferencePlanContext context, ReferenceChain chain, string schemaName, string subject)
    {
        if (context.References.ContainsSchemaName(schemaName))
        {
            return EntityDefinitionGrainResult.SchemaNameTaken(
                $"\"{context.DisplayName}\" already has a relationship with the schema name \"{schemaName}\".")
                with
            { NamesHolder = true };
        }

        var holder = chain.FindBySchemaName(schemaName);
        return holder is null ? null : ReferenceChainRefusals.SchemaName(holder, subject);
    }

    private static EntityDefinitionGrainResult? FindFieldHolder(
        ReferencePlanContext context, ReferenceChain chain, string schemaName, string subject)
    {
        var holder = context.Fields.Concat(chain.Fields).FindBySchemaName(schemaName);
        if (holder is null)
        {
            return null;
        }

        return EntityDefinitionGrainResult.SchemaNameTaken(holder.Describe(subject)) with { NamesHolder = true };
    }
}