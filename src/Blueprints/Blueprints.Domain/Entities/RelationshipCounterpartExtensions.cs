namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>
/// Finds the other side of a relationship among the related entity's references.
/// A side that points at a different reference is never taken, so another relationship stays intact.
/// </summary>
public static class RelationshipCounterpartExtensions
{
    public static T? FindCounterpart<T>(
        this IReadOnlyList<T> references,
        T side,
        Guid sourceEntityId,
        string sourceSchemaName)
        where T : class, IRelationshipSide
    {
        var candidates = references.Where(PointsAtSource).ToList();
        return FindByReverseName(candidates, side)
            ?? FindPointingBack(candidates, side)
            ?? FindOldDefault(candidates, side, sourceSchemaName);

        bool PointsAtSource(T candidate) =>
            candidate.RelatedEntityDefinitionId == sourceEntityId && ReferenceEquals(candidate, side) is false;
    }

    private static T? FindByReverseName<T>(List<T> candidates, T side)
        where T : class, IRelationshipSide
    {
        return candidates.Find(IsNamedAndAgrees);

        bool IsNamedAndAgrees(T candidate) =>
            Matches(candidate.SchemaName, side.ReverseSchemaName)
            && (candidate.ReverseSchemaName is null || Matches(candidate.ReverseSchemaName, side.SchemaName));
    }

    private static T? FindPointingBack<T>(List<T> candidates, T side)
        where T : class, IRelationshipSide
    {
        return candidates.Find(PointsBack);

        bool PointsBack(T candidate) => Matches(candidate.ReverseSchemaName, side.SchemaName);
    }

    // Relationships where neither side knows the other were named after the source entity.
    private static T? FindOldDefault<T>(List<T> candidates, T side, string sourceSchemaName)
        where T : class, IRelationshipSide
    {
        return candidates.Find(IsOldDefault);

        bool IsOldDefault(T candidate) =>
            side.ReverseSchemaName is null
            && candidate.ReverseSchemaName is null
            && Matches(candidate.SchemaName, sourceSchemaName);
    }

    private static bool Matches(string? name, string? expected) =>
        string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);
}