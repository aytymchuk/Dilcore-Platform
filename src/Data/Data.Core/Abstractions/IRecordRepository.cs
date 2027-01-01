using Newtonsoft.Json.Linq;
using FluentResults;

namespace Dilcore.Data.Core.Abstractions;

public interface IRecordRepository
{
    /// <summary>Stores a new record and answers it with its <c>id</c>.</summary>
    Task<Result<JObject>> InsertAsync(WriteRecordRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the record that has the <c>eTag</c> <paramref name="replacedETag"/>.
    /// Fails with a conflict when there is none.
    /// </summary>
    Task<Result> UpdateAsync(
        WriteRecordRequest request, long replacedETag, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the record that has this <c>eTag</c> and frees its id.
    /// Fails with a conflict when there is none.
    /// </summary>
    Task<Result> DeleteAsync(
        string entitySchemaName, Guid id, long eTag, CancellationToken cancellationToken = default);

    /// <summary>The value is null when the entity has no record with this id.</summary>
    Task<Result<StoredRecord?>> FindAsync(string entitySchemaName, Guid id, CancellationToken cancellationToken = default);

    Task<Result<bool>> HasAnyAsync(string entitySchemaName, CancellationToken cancellationToken = default);
}