namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

/// <summary>How long a change waits for the one before it, and how often a running one renews the lock.</summary>
public record ModelLockWait(int Attempts, TimeSpan Delay, TimeSpan RenewEvery)
{
    public static ModelLockWait Default { get; } =
        new(400, TimeSpan.FromMilliseconds(25), TimeSpan.FromSeconds(20));
}