namespace Dilcore.Data.Actors.Abstractions;

/// <summary>
/// Orleans grain representing a single entity record.
/// Keyed by the record id, with the tenant's system name as the key extension.
/// </summary>
[Alias("Dilcore.Data.Actors.Abstractions.IEntityDataGrain")]
public interface IEntityDataGrain : IGrainWithGuidCompoundKey
{
    [Alias("CreateAsync")]
    Task<CreateRecordGrainResult> CreateAsync(CreateRecordGrainRequest request);

    /// <summary>Null when the entity has no record with the grain's id.</summary>
    [Alias("GetAsync")]
    Task<RecordGrainResult?> GetAsync(string entitySchemaName);
}