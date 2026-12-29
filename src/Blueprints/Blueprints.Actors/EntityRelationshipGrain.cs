namespace Dilcore.Blueprints.Actors;

public class EntityRelationshipGrain : Grain, IEntityRelationshipGrain
{
    public Task<EntityDefinitionGrainResult> AddAsync(Guid entityId, AddEntityReferenceGrainCommand command) =>
        Entity(entityId).AddReferenceAsync(command);

    public Task<EntityDefinitionGrainResult> RemoveAsync(Guid entityId, RemoveEntityReferenceGrainCommand command) =>
        Entity(entityId).RemoveReferenceAsync(command);

    public Task<EntityDefinitionGrainResult> UpdateAsync(Guid entityId, UpdateEntityReferenceGrainCommand command) =>
        Entity(entityId).UpdateReferenceAsync(command);

    private IEntityDefinitionGrain Entity(Guid entityId) =>
        GrainFactory.GetGrain<IEntityDefinitionGrain>(entityId, this.GetPrimaryKeyString());
}