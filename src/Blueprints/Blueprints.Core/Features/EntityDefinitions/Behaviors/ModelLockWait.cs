namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

/// <summary>How long a change waits for the one before it.</summary>
public record ModelLockWait(int Attempts, TimeSpan Delay)
{
    public static ModelLockWait Default { get; } = new(400, TimeSpan.FromMilliseconds(25));
}