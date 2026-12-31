namespace Dilcore.Data.Actors.Abstractions;

/// <summary>
/// Orleans grain representing a single tenant entity record.
/// Keyed by <see cref="RecordGrainKey"/> (<c>{tenantId}|{entitySchemaName}|{recordId}</c>).
/// </summary>
[Alias("Dilcore.Data.Actors.Abstractions.IEntityDataGrain")]
public interface IEntityDataGrain : IGrainWithStringKey
{
    [Alias("CreateAsync")]
    Task<CreateRecordGrainResult> CreateAsync(CreateRecordGrainRequest request);
}