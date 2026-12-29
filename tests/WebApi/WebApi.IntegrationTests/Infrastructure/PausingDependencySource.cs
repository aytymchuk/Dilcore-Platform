using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Results.Abstractions;
using FluentResults;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

/// <summary>Finds nothing. Registered after the real sources, so it pauses once they have answered.</summary>
public class PausingDependencySource : IEntityDependencySource
{
    private readonly DeletionGate _gate;

    public PausingDependencySource(DeletionGate gate)
    {
        _gate = gate;
    }

    public async Task<Result<IReadOnlyList<Blocker>>> FindAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync();
        return Result.Ok<IReadOnlyList<Blocker>>([]);
    }
}