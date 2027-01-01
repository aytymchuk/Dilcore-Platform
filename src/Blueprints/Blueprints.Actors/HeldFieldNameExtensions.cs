using Dilcore.Blueprints.Domain;
using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

/// <summary>The relationship names that a generated field name of a new entity has to be numbered around.</summary>
internal static class HeldFieldNameExtensions
{
    public static TakenFieldName[] HeldFieldNames(this CreateEntityDefinitionGrainCommand command, Guid entityId)
    {
        var typed = command.References.SelectMany(TypedNames).Select(ToHeld);
        return [.. command.TakenFieldNames, .. typed];

        IEnumerable<string> TypedNames(EntityReferenceGrainParameter reference) => NamesOf(reference, entityId);

        TakenFieldName ToHeld(string name) => new()
        {
            SchemaName = name,
            OwnerDisplayName = command.DisplayName,
            IsRelationship = true
        };
    }

    // To itself or to a base, the other side is a side of the new entity too. An unknown type is refused later.
    private static IEnumerable<string> NamesOf(EntityReferenceGrainParameter reference, Guid entityId)
    {
        if (Enum.TryParse<EntityReferenceType>(reference.ReferenceType, ignoreCase: true, out var type))
        {
            var isSelf = reference.RelatedEntityDefinitionId == entityId;
            var isToBase = reference.Chain.BaseIds.Contains(reference.RelatedEntityDefinitionId);
            var reverse = isSelf || isToBase ? reference.RequestedReverseSchemaName : null;
            return Suffixed(reference.SchemaName, type).Concat(Suffixed(reverse, type.GetInverse()));
        }

        return [];
    }

    private static IEnumerable<string> Suffixed(string? schemaName, EntityReferenceType type)
    {
        if (string.IsNullOrWhiteSpace(schemaName))
        {
            return [];
        }

        var resolved = SchemaNameGenerator.SafeResolve(schemaName, schemaName);
        return resolved.IsSuccess ? [RelationshipSchemaNames.WithSuffix(resolved.Value, type)] : [];
    }
}