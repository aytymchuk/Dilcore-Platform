using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>A relationship of an entity, seen from that entity.</summary>
/// <param name="Type">Reads from this entity: <c>ManyToOne</c>, <c>OneToMany</c> or <c>OneToOne</c>.</param>
/// <param name="EntityId">The entity at the other end.</param>
/// <param name="Name">What this entity calls the other one.</param>
/// <param name="ReverseName">What the other entity calls this one.</param>
/// <param name="LeadsTo">Set when the entity at <c>EntityId</c> is in between: the one reached through it.</param>
internal sealed record EntityRelationship(
    string SchemaName,
    string Type,
    Guid EntityId,
    string? EntityName,
    string? Name,
    string? Description,
    string? ReverseSchemaName,
    string? ReverseName,
    string? ReverseDescription,
    LeadsToEntity? LeadsTo)
{
    public static EntityRelationship From(EntityReferenceDto reference) => new(
        reference.SchemaName,
        reference.ReferenceType,
        reference.RelatedEntityDefinitionId,
        reference.RelatedEntityDisplayName,
        reference.Name,
        reference.Description,
        reference.ReverseSchemaName,
        reference.ReverseName,
        reference.ReverseDescription,
        LeadsToEntity.From(reference.LeadsTo));
}