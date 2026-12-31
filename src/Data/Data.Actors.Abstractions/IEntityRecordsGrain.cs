namespace Dilcore.Data.Actors.Abstractions;

/// <summary>
/// Stateless reader grain telling whether an entity definition has stored records in the tenant database.
/// Keyed by <c>TenantGrainKey.Format(tenantId)</c>.
/// </summary>
[Alias("Dilcore.Data.Actors.Abstractions.IEntityRecordsGrain")]
public interface IEntityRecordsGrain : IGrainWithStringKey
{
    [Alias("HasRecordsAsync")]
    Task<bool> HasRecordsAsync(string entitySchemaName);
}