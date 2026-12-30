namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>The definitions below one, out of those already read by the definition they are based on.</summary>
internal static class DerivedTree
{
    /// <summary>Nearest level first, then by name. Each definition once, also when the chain loops.</summary>
    public static IReadOnlyList<EntityDefinition> Below(Guid rootId, ILookup<Guid, EntityDefinition> byBase)
    {
        var seen = new HashSet<Guid> { rootId };
        var below = new List<EntityDefinition>();
        var level = NextLevel([rootId], byBase, seen);
        while (level.Count > 0)
        {
            below.AddRange(level);
            level = NextLevel(level.Select(IdOf), byBase, seen);
        }

        return below;
    }

    private static List<EntityDefinition> NextLevel(
        IEnumerable<Guid> baseIds, ILookup<Guid, EntityDefinition> byBase, HashSet<Guid> seen)
    {
        var found = baseIds.SelectMany(BasedOn).Where(IsNew);
        return found.OrderBy(NameOf, StringComparer.OrdinalIgnoreCase).ToList();

        IEnumerable<EntityDefinition> BasedOn(Guid baseId) => byBase[baseId];

        bool IsNew(EntityDefinition entity) => seen.Add(entity.Id);
    }

    private static Guid IdOf(EntityDefinition entity) => entity.Id;

    private static string NameOf(EntityDefinition entity) => entity.DisplayName;
}