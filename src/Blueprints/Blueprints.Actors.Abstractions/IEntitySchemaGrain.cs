namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>
/// Reads the shape of an entity by its schema name, for the tenant in the key (see TenantGrainKey).
/// It reads saved definitions and never takes part in a change.
/// </summary>
public interface IEntitySchemaGrain : IGrainWithStringKey
{
    Task<EntitySchemaGrainResult> GetBySchemaNameAsync(string schemaName);
}