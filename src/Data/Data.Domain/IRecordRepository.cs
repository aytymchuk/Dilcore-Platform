using FluentResults;

namespace Dilcore.Data.Domain;

public interface IRecordRepository
{
    Task<Result<StoredRecord?>> GetByIdAsync(
        string entitySchemaName,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<StoredRecord>> InsertAsync(
        InsertRecordRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> HasAnyAsync(
        string entitySchemaName,
        CancellationToken cancellationToken = default);
}