using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>An entity based on this one, directly or through others.</summary>
internal sealed record DerivedEntity(Guid Id, string Name, IReadOnlyList<DerivedRelationship> Relationships)
{
    public static DerivedEntity From(DerivedEntityDto derived) => new(
        derived.EntityId,
        derived.EntityDisplayName,
        derived.References.Select(DerivedRelationship.From).ToList());
}