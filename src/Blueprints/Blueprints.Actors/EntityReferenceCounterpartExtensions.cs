namespace Dilcore.Blueprints.Actors;

/// <summary>
/// Finds the other side of a relationship among the related entity's references.
/// A side that points at a different reference is never taken, so another relationship stays intact.
/// </summary>
public static class EntityReferenceCounterpartExtensions
{
    public static string? FindCounterpartSchemaName(
        this IReadOnlyList<EntityReferenceGrainDto> references,
        EntityReferenceGrainDto removed,
        Guid sourceEntityId,
        string sourceSchemaName)
    {
        var candidates = references.Where(PointsAtSource).ToList();
        var counterpart = FindByReverseName(candidates, removed)
            ?? FindPointingBack(candidates, removed)
            ?? FindOldDefault(candidates, removed, sourceSchemaName);
        return counterpart?.SchemaName;

        bool PointsAtSource(EntityReferenceGrainDto candidate) =>
            candidate.RelatedEntityDefinitionId == sourceEntityId;
    }

    private static EntityReferenceGrainDto? FindByReverseName(
        List<EntityReferenceGrainDto> candidates,
        EntityReferenceGrainDto removed)
    {
        return candidates.Find(IsNamedAndAgrees);

        bool IsNamedAndAgrees(EntityReferenceGrainDto candidate) =>
            Matches(candidate.SchemaName, removed.ReverseSchemaName)
            && (candidate.ReverseSchemaName is null || Matches(candidate.ReverseSchemaName, removed.SchemaName));
    }

    private static EntityReferenceGrainDto? FindPointingBack(
        List<EntityReferenceGrainDto> candidates,
        EntityReferenceGrainDto removed)
    {
        return candidates.Find(PointsBack);

        bool PointsBack(EntityReferenceGrainDto candidate) =>
            Matches(candidate.ReverseSchemaName, removed.SchemaName);
    }

    // Relationships where neither side knows the other were named after the source entity.
    private static EntityReferenceGrainDto? FindOldDefault(
        List<EntityReferenceGrainDto> candidates,
        EntityReferenceGrainDto removed,
        string sourceSchemaName)
    {
        return candidates.Find(IsOldDefault);

        bool IsOldDefault(EntityReferenceGrainDto candidate) =>
            removed.ReverseSchemaName is null
            && candidate.ReverseSchemaName is null
            && Matches(candidate.SchemaName, sourceSchemaName);
    }

    private static bool Matches(string? name, string? expected) =>
        string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);
}