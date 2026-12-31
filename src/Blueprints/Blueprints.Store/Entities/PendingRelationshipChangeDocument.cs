using Dilcore.MongoDB.Abstractions;

namespace Dilcore.Blueprints.Store.Entities;

public sealed class PendingRelationshipChangeDocument : IDocumentEntity<Guid>
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string? TenantName { get; set; }
    public string? TenantStorageIdentifier { get; set; }
    public Guid ChangeId { get; set; }
    public required string Kind { get; set; }
    public required string Phase { get; set; }
    public Guid SourceEntityId { get; set; }
    public List<PendingRelationshipStepDocument> Steps { get; set; } = [];
    public PlannedEntitySnapshotDocument? EntityToCreate { get; set; }
    public EntityReferenceDocument? RemovedReference { get; set; }
    public int ApplyAttempts { get; set; }
    public int RollbackAttempts { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}