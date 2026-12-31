namespace Dilcore.Blueprints.Actors;

public class RelationshipRecoveryOptions
{
    public int MaxRetryAttempts { get; set; } = 3;

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(50);

    public TimeSpan ReminderDueTime { get; set; } = TimeSpan.FromMinutes(1);

    public TimeSpan ReminderPeriod { get; set; } = TimeSpan.FromMinutes(1);
}