using Newtonsoft.Json.Linq;
using FluentResults;

namespace Dilcore.Data.Core.Abstractions;

public interface IRecordRepository
{
    /// <summary>Stores a new record and answers it with its <c>id</c>.</summary>
    Task<Result<JObject>> InsertAsync(InsertRecordRequest request, CancellationToken cancellationToken = default);

    /// <summary>The value is null when the entity has no record with this id.</summary>
    Task<Result<StoredRecord?>> FindAsync(string entitySchemaName, Guid id, CancellationToken cancellationToken = default);

    Task<Result<bool>> HasAnyAsync(string entitySchemaName, CancellationToken cancellationToken = default);
}