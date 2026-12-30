namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>The bases of a definition, nearest first, and the definitions based on it.</summary>
public record EntityFamily(IReadOnlyList<EntityDefinition> Bases, IReadOnlyList<EntityDefinition> Derived)
{
    public static EntityFamily None { get; } = new([], []);
}