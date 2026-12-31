using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Results.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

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
    private readonly ILogger<SerializeModelChangesBehavior<TRequest, TResponse>> _logger;

    public SerializeModelChangesBehavior(
        EntityDefinitionGrainAccessor grains,
        ModelLockWait wait,
        ILogger<SerializeModelChangesBehavior<TRequest, TResponse>> logger)
    {
        _grains = grains;
        _wait = wait;
        _logger = logger;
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

        return new TResponse().WithError(new ConflictError(BusyMessage, ProblemDetailsConstants.ModelBusy));
    }

    private async Task<TResponse> RunHoldingAsync(
        IEntityModelLockGrain modelLock,
        Guid holder,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        using var finished = new CancellationTokenSource();
        var renewal = RenewUntilAsync(modelLock, holder, finished.Token);
        try
        {
            await _grains.GetRelationships().DrainPendingAsync();
            return await next(cancellationToken);
        }
        finally
        {
            await finished.CancelAsync();
            await renewal;
            await modelLock.ReleaseAsync(holder);
        }
    }

    // Not tied to the request: a command that was cancelled can still be saving.
    private async Task RenewUntilAsync(IEntityModelLockGrain modelLock, Guid holder, CancellationToken finished)
    {
        while (await IsRenewalDueAsync(finished))
        {
            await RenewAsync(modelLock, holder);
        }
    }

    private async Task<bool> IsRenewalDueAsync(CancellationToken finished)
    {
        await Task.Delay(_wait.RenewEvery, finished).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return finished.IsCancellationRequested == false;
    }

    // A failed renewal must not fail a command that may have saved; the next one is tried in time.
    private async Task RenewAsync(IEntityModelLockGrain modelLock, Guid holder)
    {
        var renewal = modelLock.RenewAsync(holder);
        await renewal.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (renewal.IsFaulted)
        {
            _logger.LogModelLockNotRenewed(renewal.Exception);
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