namespace Dilcore.Blueprints.Store.Entities;

public sealed class PendingRelationshipStepDocument
{
    public Guid EntityId { get; set; }
    public EntityReferenceDocument? Before { get; set; }
    public EntityReferenceDocument? After { get; set; }
    public bool KeepNameFreeOnUndo { get; set; }
}