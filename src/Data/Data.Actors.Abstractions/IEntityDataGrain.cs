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

    /// <summary>Changes the values sent and keeps the rest, if the record still has the request's <c>eTag</c>.</summary>
    [Alias("UpdateAsync")]
    Task<UpdateRecordGrainResult> UpdateAsync(UpdateRecordGrainRequest request);

    /// <summary>Deletes the record for good, if it still has this <c>eTag</c>.</summary>
    [Alias("DeleteAsync")]
    Task<DeleteRecordGrainResult> DeleteAsync(string entitySchemaName, long eTag);

    /// <summary>Forgets the held record, after another record's write has changed it.</summary>
    [Alias("ReloadAsync")]
    Task ReloadAsync();

    /// <summary>Null when the entity has no record with the grain's id.</summary>
    [Alias("GetAsync")]
    Task<RecordGrainResult?> GetAsync(string entitySchemaName);
}