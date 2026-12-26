namespace Dilcore.Blueprints.Actors;

public static class EntityReferenceCollectionExtensions
{
    public static int FindIndexBySchemaName(this IReadOnlyList<EntityReferenceGrainDto> references, string schemaName) =>
        FindIndexBySchemaName(references, schemaName, 0);

    public static int FindIndexByRelatedEntityId(this IReadOnlyList<EntityReferenceGrainDto> references, Guid relatedEntityId) =>
        FindIndexByRelatedEntityId(references, relatedEntityId, 0);

    public static bool ContainsSchemaName(this IEnumerable<EntityReferenceGrainDto> references, string schemaName)
    {
        return references.Any(MatchesSchemaName);

        bool MatchesSchemaName(EntityReferenceGrainDto reference) =>
            reference.SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase);
    }

    private static int FindIndexBySchemaName(
        IReadOnlyList<EntityReferenceGrainDto> references,
        string schemaName,
        int index)
    {
        if (index >= references.Count)
        {
            return -1;
        }

        if (references[index].SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase))
        {
            return index;
        }

        return FindIndexBySchemaName(references, schemaName, index + 1);
    }

    private static int FindIndexByRelatedEntityId(
        IReadOnlyList<EntityReferenceGrainDto> references,
        Guid relatedEntityId,
        int index)
    {
        if (index >= references.Count)
        {
            return -1;
        }

        if (references[index].RelatedEntityDefinitionId == relatedEntityId)
        {
            return index;
        }

        return FindIndexByRelatedEntityId(references, relatedEntityId, index + 1);
    }
}
