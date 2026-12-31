using Dilcore.MongoDB.Abstractions;

namespace Dilcore.Blueprints.Store.Entities;

public sealed class PendingRelationshipChangeDocument : IDocumentEntity<Guid>
{
    public Guid Id { get; set; }

    public required string PayloadJson { get; set; }
}