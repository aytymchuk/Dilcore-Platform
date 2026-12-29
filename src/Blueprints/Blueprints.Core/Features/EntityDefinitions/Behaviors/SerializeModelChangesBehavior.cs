using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Results.Abstractions;
using MediatR;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

/// <summary>Holds the workspace's model lock while a change is checked and saved.</summary>
public class SerializeModelChangesBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IEntityModelChange
    where TResponse : ResultBase<TResponse>, new()
{
    private const string BusyMessage = "Another change to the model is still in progress. Try again.";

    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly ModelLockWait _wait;

    public SerializeModelChangesBehavior(EntityDefinitionGrainAccessor grains, ModelLockWait wait)
    {
        _grains = grains;
        _wait = wait;
    }

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var modelLock = _grains.GetModelLock();
        var holder = Guid.CreateVersion7();
        if (await AcquireAsync(modelLock, holder, cancellationToken))
        {
            return await RunHoldingAsync(modelLock, holder, next, cancellationToken);
        }

        return new TResponse().WithError(new ConflictError(BusyMessage));
    }

    private static async Task<TResponse> RunHoldingAsync(
        IEntityModelLockGrain modelLock,
        Guid holder,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        try
        {
            return await next(cancellationToken);
        }
        finally
        {
            await modelLock.ReleaseAsync(holder);
        }
    }

    private async Task<bool> AcquireAsync(
        IEntityModelLockGrain modelLock, Guid holder, CancellationToken cancellationToken)
    {
        var isAcquired = await modelLock.TryAcquireAsync(holder);
        var attemptsLeft = _wait.Attempts;
        var isWaiting = isAcquired == false && attemptsLeft > 0;
        while (isWaiting)
        {
            await Task.Delay(_wait.Delay, cancellationToken);
            isAcquired = await modelLock.TryAcquireAsync(holder);
            isWaiting = isAcquired == false && --attemptsLeft > 0;
        }

        return isAcquired;
    }
}