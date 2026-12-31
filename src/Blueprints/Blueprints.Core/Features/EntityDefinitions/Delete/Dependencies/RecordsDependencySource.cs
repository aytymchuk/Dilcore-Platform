using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using Orleans;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;

/// <summary>Stored records of a concrete entity definition.</summary>
public class RecordsDependencySource : IEntityDependencySource
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenantContext;

    public RecordsDependencySource(IGrainFactory grainFactory, ITenantContext tenantContext)
    {
        _grainFactory = grainFactory;
        _tenantContext = tenantContext;
    }

    public async Task<Result<IReadOnlyList<Blocker>>> FindAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        if (entity.IsAbstract)
        {
            return Result.Ok<IReadOnlyList<Blocker>>([]);
        }

        var grain = _grainFactory.GetGrain<IEntityRecordsGrain>(TenantGrainKey.Format(_tenantContext.Id));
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