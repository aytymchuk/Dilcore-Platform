using Dilcore.Data.Domain;
using FluentResults;

namespace Dilcore.Data.Core.Abstractions;

public interface IRecordRepository
{
    Task<Result<bool>> ExistsAsync(string entitySchemaName, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Stores a record whose values are Extended JSON. A taken id answers a conflict.</summary>
    Task<Result> InsertAsync(InsertRecordRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> HasAnyAsync(string entitySchemaName, CancellationToken cancellationToken = default);
}