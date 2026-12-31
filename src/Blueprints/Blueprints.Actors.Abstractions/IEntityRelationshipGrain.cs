namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>
/// The one way into operations that change both sides of a relationship. There is one per tenant, keyed by
/// the tenant id, and it runs one operation at a time, so two entity grains never wait for each other.
/// </summary>
public interface IEntityRelationshipGrain : IGrainWithStringKey
{
    Task<EntityDefinitionGrainResult> AddAsync(Guid entityId, AddEntityReferenceGrainCommand command);

    Task<EntityDefinitionGrainResult> RemoveAsync(Guid entityId, RemoveEntityReferenceGrainCommand command);

    Task<EntityDefinitionGrainResult> UpdateAsync(Guid entityId, UpdateEntityReferenceGrainCommand command);

    Task<EntityDefinitionGrainResult> CreateEntityAsync(Guid entityId, CreateEntityDefinitionGrainCommand command);

    Task DrainPendingAsync();
}