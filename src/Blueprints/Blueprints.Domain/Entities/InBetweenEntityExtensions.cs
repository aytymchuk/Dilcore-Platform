namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>
/// An entity in between connects two others: it has exactly two relationships and both "belong to one".
/// This follows from the relationships and is not stored.
/// </summary>
public static class InBetweenEntityExtensions
{
    private const int ConnectedSides = 2;

    public static bool IsInBetween(this EntityDefinition entity) =>
        entity.References.Count == ConnectedSides && entity.References.All(BelongsToOne);

    /// <summary>The side that leads on from an entity in between, when entered through the given one.</summary>
    public static EntityReference? FindFarSide(this EntityDefinition entity, EntityReference? nearSide)
    {
        var leadsOn = nearSide is not null && entity.IsInBetween();
        if (leadsOn)
        {
            return entity.References.Single(side => ReferenceEquals(side, nearSide) is false);
        }

        return null;
    }

    private static bool BelongsToOne(EntityReference side) => side.ReferenceType == EntityReferenceType.ManyToOne;
}