using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints;

/// <summary>What the relationships of an entity say about the entities at their other ends.</summary>
internal static class RelatedEntities
{
    private const int SidesInBetween = 2;
    private const string BelongsToOneType = "ManyToOne";

    public static string Name(EntityReferenceDto reference) =>
        reference.RelatedEntityDisplayName ?? reference.RelatedEntitySchemaName;

    /// <summary>
    /// The two names an entity in between connects, which has exactly two relationships and both belong to one.
    /// Empty for any other entity.
    /// </summary>
    public static List<string> Connects(List<EntityReferenceDto> references)
    {
        var isInBetween = references.Count == SidesInBetween && references.All(BelongsToOne);
        if (isInBetween)
        {
            return references.Select(Name).ToList();
        }

        return [];
    }

    private static bool BelongsToOne(EntityReferenceDto reference) => reference.ReferenceType == BelongsToOneType;
}