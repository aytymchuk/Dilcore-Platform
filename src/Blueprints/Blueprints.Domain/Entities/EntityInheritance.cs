namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>What a definition takes from its bases, and which entities are based on it. Never stored.</summary>
public record EntityInheritance(BaseChain Chain, IReadOnlyList<DerivedDefinition> Derived, bool IsDerivedIncomplete = false)
{
    public static EntityInheritance None { get; } = new(new BaseChain([], false), []);
}