namespace Dilcore.Blueprints.Actors;

[GenerateSerializer]
public sealed class EntityRelationshipGrainState
{
    [Id(0)]
    public PendingRelationshipChange? Pending { get; set; }
}