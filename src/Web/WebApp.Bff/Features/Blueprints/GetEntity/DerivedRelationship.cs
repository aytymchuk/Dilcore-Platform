using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>What a relationship of a derived entity is called, which this entity cannot use.</summary>
internal sealed record DerivedRelationship(string SchemaName, string? Name)
{
    public static DerivedRelationship From(DerivedReferenceDto reference) =>
        new(reference.SchemaName, reference.Name);
}