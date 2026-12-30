namespace Dilcore.Blueprints.Actors;

/// <summary>What the sides of a chain are called.</summary>
internal static class ReferenceChainExtensions
{
    public static TakenReferenceName? FindByName(this ReferenceChain chain, string? name)
    {
        return chain.Taken.FirstOrDefault(IsNamed);

        bool IsNamed(TakenReferenceName side) => RelationshipNameExtensions.IsSameName(side.Name, name);
    }

    public static TakenReferenceName? FindBySchemaName(this ReferenceChain chain, string schemaName)
    {
        return chain.Taken.FirstOrDefault(IsNamed);

        bool IsNamed(TakenReferenceName side) => IsSameSchemaName(side.SchemaName, schemaName);
    }

    /// <summary>The chain with one more side, when the entity that gets it is part of the chain.</summary>
    public static ReferenceChain Including(
        this ReferenceChain chain, Guid ownerId, string ownerDisplayName, EntityReferenceGrainDto side)
    {
        var isDerived = chain.DerivedIds.Contains(ownerId);
        var isInChain = isDerived || chain.BaseIds.Contains(ownerId);
        if (isInChain)
        {
            var taken = new TakenReferenceName
            {
                EntityId = ownerId,
                OwnerDisplayName = ownerDisplayName,
                IsOwnerDerived = isDerived,
                Name = side.Name,
                SchemaName = side.SchemaName
            };
            return chain with { Taken = [.. chain.Taken, taken] };
        }

        return chain;
    }

    public static ReferenceChain Without(this ReferenceChain chain, Guid ownerId, string schemaName)
    {
        return chain with { Taken = chain.Taken.Where(IsAnother).ToArray() };

        bool IsAnother(TakenReferenceName side) =>
            side.EntityId != ownerId || IsSameSchemaName(side.SchemaName, schemaName) == false;
    }

    private static bool IsSameSchemaName(string first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}