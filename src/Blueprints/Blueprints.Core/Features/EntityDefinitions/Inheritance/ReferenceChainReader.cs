using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>The relationship and field names that the sides of a definition cannot newly take.</summary>
public class ReferenceChainReader
{
    private readonly IEntityDefinitionRepository _repository;
    private readonly InheritanceReader _inheritance;

    public ReferenceChainReader(IEntityDefinitionRepository repository, InheritanceReader inheritance)
    {
        _repository = repository;
        _inheritance = inheritance;
    }

    public async Task<Result<ReferenceChains>> ReadPairAsync(
        Guid entityId, Guid relatedId, CancellationToken cancellationToken)
    {
        var own = await ReadAsync(entityId, cancellationToken);
        if (own.IsFailed)
        {
            return own.ToResult<ReferenceChains>();
        }

        var related = await ReadAsync(relatedId, cancellationToken);
        if (related.IsFailed)
        {
            return related.ToResult<ReferenceChains>();
        }

        return Result.Ok(new ReferenceChains(own.Value, related.Value));
    }

    /// <summary>The chains of the two sides of a saved relationship. There are none when the side is missing.</summary>
    public async Task<Result<ReferenceChains>> ReadForSideAsync(
        Guid entityId, string schemaName, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(entityId, cancellationToken);
        if (entity.IsFailed)
        {
            return entity.ToResult<ReferenceChains>();
        }

        if (entity.Value?.References.FirstOrDefault(IsAsked) is { } side)
        {
            return await ReadPairAsync(entityId, side.RelatedEntityDefinitionId, cancellationToken);
        }

        return Result.Ok(ReferenceChains.None);

        bool IsAsked(EntityReference candidate) =>
            candidate.SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The relationships of a new entity, each with the chains of its two sides.</summary>
    public async Task<Result<EntityReferenceGrainParameter[]>> ReadForCreateAsync(
        Guid? baseId, EntityReferenceGrainParameter[] references, CancellationToken cancellationToken)
    {
        if (references.Length == 0)
        {
            return Result.Ok(references);
        }

        var family = await _inheritance.ReadNewFamilyAsync(baseId, cancellationToken);
        if (family.IsFailed)
        {
            return family.ToResult<EntityReferenceGrainParameter[]>();
        }

        return await AddRelatedChainsAsync(ToChain(family.Value), references, cancellationToken);
    }

    private async Task<Result<EntityReferenceGrainParameter[]>> AddRelatedChainsAsync(
        ReferenceChain own, EntityReferenceGrainParameter[] references, CancellationToken cancellationToken)
    {
        var chained = new List<Result<EntityReferenceGrainParameter>>();
        foreach (var reference in references)
        {
            chained.Add(await AddChainsAsync(own, reference, cancellationToken));
        }

        if (chained.FirstOrDefault(IsFailed) is { } failed)
        {
            return failed.ToResult<EntityReferenceGrainParameter[]>();
        }

        return Result.Ok(chained.Select(ValueOf).ToArray());
    }

    private async Task<Result<EntityReferenceGrainParameter>> AddChainsAsync(
        ReferenceChain own, EntityReferenceGrainParameter reference, CancellationToken cancellationToken)
    {
        var related = await ReadAsync(reference.RelatedEntityDefinitionId, cancellationToken);
        if (related.IsFailed)
        {
            return related.ToResult<EntityReferenceGrainParameter>();
        }

        return Result.Ok(reference with { Chain = own, RelatedChain = related.Value });
    }

    private static bool IsFailed(Result<EntityReferenceGrainParameter> read) => read.IsFailed;

    private static EntityReferenceGrainParameter ValueOf(Result<EntityReferenceGrainParameter> read) => read.Value;

    private async Task<Result<ReferenceChain>> ReadAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var family = await _inheritance.ReadFamilyAsync(entityId, cancellationToken);
        if (family.IsFailed)
        {
            return family.ToResult<ReferenceChain>();
        }

        return Result.Ok(ToChain(family.Value));
    }

    private static ReferenceChain ToChain(EntityFamily family) => new()
    {
        BaseIds = family.Bases.Select(IdOf).ToArray(),
        DerivedIds = family.Derived.Select(IdOf).ToArray(),
        Taken = family.Bases.SelectMany(BaseSides).Concat(family.Derived.SelectMany(DerivedSides)).ToArray(),
        Fields = TakenFieldNamesReader.FieldAndRemovedSideNames(family).ToArray()
    };

    private static Guid IdOf(EntityDefinition entity) => entity.Id;

    private static IEnumerable<TakenReferenceName> BaseSides(EntityDefinition owner) => SidesOf(owner, isDerived: false);

    private static IEnumerable<TakenReferenceName> DerivedSides(EntityDefinition owner) =>
        SidesOf(owner, isDerived: true);

    private static IEnumerable<TakenReferenceName> SidesOf(EntityDefinition owner, bool isDerived)
    {
        return owner.References.Select(ToTakenName);

        TakenReferenceName ToTakenName(EntityReference side) => new()
        {
            EntityId = owner.Id,
            OwnerDisplayName = owner.DisplayName,
            IsOwnerDerived = isDerived,
            Name = side.Name,
            SchemaName = side.SchemaName
        };
    }
}