using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>An entity based on this one, directly or through others.</summary>
/// <param name="BasedOnId">The entity it is directly based on.</param>
internal sealed record DerivedEntity(
    Guid Id, string Name, Guid? BasedOnId, IReadOnlyList<DerivedRelationship> Relationships)
{
    public static DerivedEntity From(DerivedEntityDto derived) => new(
        derived.EntityId,
        derived.EntityDisplayName,
        derived.BasedOnEntityId,
        derived.References.Select(DerivedRelationship.From).ToList());
}