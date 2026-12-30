using Dilcore.Blueprints.Actors.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>The chain of an entity and that of the entity it is related to.</summary>
public record ReferenceChains(ReferenceChain Own, ReferenceChain Related)
{
    public static ReferenceChains None { get; } = new(new ReferenceChain(), new ReferenceChain());
}