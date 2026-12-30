using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>The top-level field names that a new field of a definition cannot take.</summary>
public class TakenFieldNamesReader
{
    private readonly IEntityDefinitionRepository _repository;
    private readonly InheritanceReader _inheritance;

    public TakenFieldNamesReader(IEntityDefinitionRepository repository, InheritanceReader inheritance)
    {
        _repository = repository;
        _inheritance = inheritance;
    }

    public async Task<Result<TakenFieldName[]>> ReadForCreateAsync(Guid? baseId, CancellationToken cancellationToken)
    {
        // The new entity has no id yet, so no base can be the entity itself.
        var (chain, storage) = await _inheritance.ReadBasesAsync(Guid.Empty, baseId, cancellationToken);
        if (storage.IsFailed)
        {
            return storage.ToResult<TakenFieldName[]>();
        }

        return Result.Ok(chain.Bases.SelectMany(BaseNames).ToArray());
    }

    /// <summary>The names of the bases, then those of the entities based on the entity.</summary>
    public async Task<Result<TakenFieldName[]>> ReadForUpdateAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(entityId, cancellationToken);
        if (entity.IsFailed)
        {
            return entity.ToResult<TakenFieldName[]>();
        }

        if (entity.Value is { } found)
        {
            return await ReadAroundAsync(found, cancellationToken);
        }

        return Result.Ok<TakenFieldName[]>([]);
    }

    private async Task<Result<TakenFieldName[]>> ReadAroundAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        var (chain, storage) = await _inheritance.ReadBasesAsync(
            entity.Id, entity.ExtendsEntityId, cancellationToken);
        if (storage.IsFailed)
        {
            return storage.ToResult<TakenFieldName[]>();
        }

        var derived = await _inheritance.ReadDerivedAsync(entity.Id, cancellationToken);
        if (derived.IsFailed)
        {
            return derived.ToResult<TakenFieldName[]>();
        }

        return Result.Ok(chain.Bases.SelectMany(BaseNames).Concat(derived.Value.SelectMany(DerivedNames)).ToArray());
    }

    private static IEnumerable<TakenFieldName> BaseNames(EntityDefinition owner) => NamesOf(owner, isDerived: false);

    private static IEnumerable<TakenFieldName> DerivedNames(EntityDefinition owner) => NamesOf(owner, isDerived: true);

    private static IEnumerable<TakenFieldName> NamesOf(EntityDefinition owner, bool isDerived)
    {
        return owner.Fields.Select(ToTakenName);

        TakenFieldName ToTakenName(FieldDefinition field) => new()
        {
            SchemaName = field.SchemaName,
            OwnerDisplayName = owner.DisplayName,
            IsOwnerDerived = isDerived
        };
    }
}