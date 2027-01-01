namespace Dilcore.Data.Actors.Abstractions;

/// <summary>
/// Stateless reader grain telling whether an entity definition has stored records in the tenant database.
/// Keyed by the entity definition id.
/// </summary>
[Alias("Dilcore.Data.Actors.Abstractions.IEntityRecordsGrain")]
public interface IEntityRecordsGrain : IGrainWithGuidKey
{
    [Alias("HasRecordsAsync")]
    Task<bool> HasRecordsAsync(string entitySchemaName);
}