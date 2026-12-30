namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>The entity on the far side of an entity in between.</summary>
public record LinkedEntity(Guid EntityId, string EntityDisplayName);