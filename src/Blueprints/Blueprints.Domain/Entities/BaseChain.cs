namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>The bases of an entity, nearest first, and whether some of them are missing.</summary>
public record BaseChain(IReadOnlyList<EntityDefinition> Bases, bool IsIncomplete);