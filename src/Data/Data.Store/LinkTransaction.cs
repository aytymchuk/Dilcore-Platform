using Dilcore.Data.Core.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using MongoDB.Driver;

namespace Dilcore.Data.Store;

internal static class LinkTransaction
{
    // A transaction that meets a parallel one is run again, and then sees what the other has written.
    public static async Task<Result<IReadOnlyList<Guid>>> RunAsync(
        IMongoClient client,
        Func<IClientSessionHandle, CancellationToken, Task<IReadOnlyList<Guid>>> write,
        CancellationToken cancellationToken)
    {
        using var session = await client.StartSessionAsync(cancellationToken: cancellationToken);
        try
        {
            var changed = await session.WithTransactionAsync(write, cancellationToken: cancellationToken);
            return Result.Ok(changed);
        }
        catch (LinkRefusedException refused)
        {
            return Result.Fail<IReadOnlyList<Guid>>(refused.Error);
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            return Result.Fail<IReadOnlyList<Guid>>(Duplicate(ex));
        }
    }

    private static ConflictError Duplicate(MongoWriteException exception) =>
        LinkIndexes.Refused(exception)
            ? new LinkTakenError()
            : new ConflictError("A record with the specified identifier already exists.");
}