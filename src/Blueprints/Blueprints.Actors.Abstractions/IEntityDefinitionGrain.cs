namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>
/// Orleans grain representing an entity definition in the Blueprint system.
/// Grain key is the entity definition Id (Guid) plus the tenant Id as the key extension.
/// </summary>
public interface IEntityDefinitionGrain : IGrainWithGuidCompoundKey
{
    Task<EntityDefinitionGrainResult> CreateAsync(CreateEntityDefinitionGrainCommand command);

    Task<EntityDefinitionGrainDto?> GetAsync();

    Task<EntityDefinitionGrainResult> UpdateAsync(UpdateEntityDefinitionGrainCommand command);

    Task<EntityDefinitionGrainResult> DeleteAsync();

    Task<EntityDefinitionGrainResult> AddReferenceAsync(AddEntityReferenceGrainCommand command);

    Task<EntityDefinitionGrainResult> RemoveReferenceAsync(RemoveEntityReferenceGrainCommand command);

    /// <summary>Changes the texts of both sides of a relationship.</summary>
    Task<EntityDefinitionGrainResult> UpdateReferenceAsync(UpdateEntityReferenceGrainCommand command);

    /// <summary>Saves this side exactly as given. Never calls the related entity.</summary>
    Task<EntityDefinitionGrainResult> PutReferenceAsync(EntityReferenceGrainDto reference);

    /// <summary>Saves new texts of an existing side, unless it takes a name in use. Never calls the related entity.</summary>
    Task<EntityDefinitionGrainResult> RenameReferenceAsync(EntityReferenceGrainDto reference);
}