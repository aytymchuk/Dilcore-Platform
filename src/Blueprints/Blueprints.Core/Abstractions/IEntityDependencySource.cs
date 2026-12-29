using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Abstractions;

/// <summary>One kind of thing that depends on an entity definition and blocks its deletion.</summary>
public interface IEntityDependencySource
{
    Task<Result<IReadOnlyList<Blocker>>> FindAsync(EntityDefinition entity, CancellationToken cancellationToken);
}