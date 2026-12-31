namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>An entity based on a definition, with its own relationships, whose names the definition cannot take.</summary>
public record DerivedDefinition(
    Guid EntityId, string EntityDisplayName, Guid? BasedOnEntityId, IReadOnlyList<EntityReference> References);