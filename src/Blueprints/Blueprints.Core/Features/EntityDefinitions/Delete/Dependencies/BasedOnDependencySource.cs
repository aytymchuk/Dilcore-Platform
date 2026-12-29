using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;

/// <summary>Entities that are based on this one.</summary>
public class BasedOnDependencySource : IEntityDependencySource
{
    private readonly IEntityDefinitionRepository _repository;

    public BasedOnDependencySource(IEntityDefinitionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<Blocker>>> FindAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        var derived = await _repository.GetByExtendsEntityIdAsync(entity.Id, cancellationToken);
        if (derived.IsFailed)
        {
            return derived.ToResult<IReadOnlyList<Blocker>>();
        }

        return Result.Ok<IReadOnlyList<Blocker>>(derived.Value.OrderBy(NameOf).Select(ToBlocker).ToList());
    }

    private static string NameOf(EntityDefinition derived) => derived.DisplayName;

    private static Blocker ToBlocker(EntityDefinition derived) =>
        new(derived.Id, derived.DisplayName, DependencyKinds.BasedOn);
}