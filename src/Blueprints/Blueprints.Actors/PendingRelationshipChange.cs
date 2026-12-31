namespace Dilcore.Blueprints.Actors;

[GenerateSerializer]
public sealed class PendingRelationshipChange
{
    [Id(0)]
    public Guid ChangeId { get; set; }

    [Id(1)]
    public Guid TenantId { get; set; }

    [Id(2)]
    public string? TenantName { get; set; }

    [Id(3)]
    public string? TenantStorageIdentifier { get; set; }

    [Id(4)]
    public PendingChangeKind Kind { get; set; }

    [Id(5)]
    public PendingChangePhase Phase { get; set; }

    [Id(6)]
    public Guid SourceEntityId { get; set; }

    [Id(7)]
    public List<PendingRelationshipStep> Steps { get; set; } = [];

    [Id(8)]
    public PlannedEntityDefinitionGrainDto? EntityToCreate { get; set; }

    [Id(9)]
    public EntityReferenceGrainDto? RemovedReference { get; set; }

    [Id(10)]
    public int ApplyAttempts { get; set; }

    [Id(11)]
    public int RollbackAttempts { get; set; }

    [Id(12)]
    public DateTime CreatedAtUtc { get; set; }
}