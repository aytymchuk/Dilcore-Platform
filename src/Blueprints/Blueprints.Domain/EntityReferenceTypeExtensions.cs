namespace Dilcore.Blueprints.Domain.Entities;

public static class EntityReferenceTypeExtensions
{
    /// <summary>The "many" side stores the link. For one-to-one, the side that declared the relationship does.</summary>
    public static bool OwnsLink(this EntityReferenceType type, bool isDeclaringSide) => type switch
    {
        EntityReferenceType.OneToOne => isDeclaringSide,
        EntityReferenceType.OneToMany => false,
        EntityReferenceType.ManyToOne => true,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown reference type.")
    };

    public static EntityReferenceType GetInverse(this EntityReferenceType type) => type switch
    {
        EntityReferenceType.OneToOne => EntityReferenceType.OneToOne,
        EntityReferenceType.OneToMany => EntityReferenceType.ManyToOne,
        EntityReferenceType.ManyToOne => EntityReferenceType.OneToMany,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown reference type.")
    };
}