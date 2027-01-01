namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>Finds an entity definition by its schema name. Keyed by <c>TenantGrainKey.Format(tenantId)</c>.</summary>
[Alias("Dilcore.Blueprints.Actors.Abstractions.IEntitySchemaGrain")]
public interface IEntitySchemaGrain : IGrainWithStringKey
{
    /// <summary>
    /// The definition with the fields and relationships of its bases added to its own, and its own win.
    /// Null when the workspace has no entity of that name.
    /// </summary>
    [Alias("GetBySchemaNameAsync")]
    Task<EntityDefinitionGrainDto?> GetBySchemaNameAsync(string schemaName);

    /// <summary>
    /// The entity's own relationships, those of its bases left out. Empty when the workspace has no such entity.
    /// </summary>
    [Alias("GetRelationshipFieldsAsync")]
    Task<RelationshipFieldGrainDto[]> GetRelationshipFieldsAsync(string schemaName);
}