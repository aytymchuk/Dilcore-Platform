using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using Orleans;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;

/// <summary>Stored records of an entity definition.</summary>
public class RecordsDependencySource : IEntityDependencySource
{
    private readonly IGrainFactory _grainFactory;

    public RecordsDependencySource(IGrainFactory grainFactory)
    {
        _grainFactory = grainFactory;
    }

    public async Task<Result<IReadOnlyList<Blocker>>> FindAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        // An entity can be made abstract after its records were stored, so every entity is asked about.
        var grain = _grainFactory.GetGrain<IEntityRecordsGrain>(entity.Id);
        var hasRecords = await grain.HasRecordsAsync(entity.SchemaName);
        if (hasRecords)
        {
            return Result.Ok<IReadOnlyList<Blocker>>([ToBlocker(entity)]);
        }

        return Result.Ok<IReadOnlyList<Blocker>>([]);
    }

    private static Blocker ToBlocker(EntityDefinition entity) =>
        new(entity.Id, entity.DisplayName, DependencyKinds.Records);
}