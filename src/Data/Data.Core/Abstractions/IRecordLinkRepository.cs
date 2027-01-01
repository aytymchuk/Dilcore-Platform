using FluentResults;

namespace Dilcore.Data.Core.Abstractions;

/// <summary>Reads and writes the links between records. A link is a record id kept under the relationship name.</summary>
public interface IRecordLinkRepository
{
    /// <summary>
    /// Writes a record and the records that have to link to it, all or nothing. Answers the ids of the other
    /// records that were changed. Fails with <see cref="LinkTakenError"/>, <see cref="LinkMissingError"/> or a conflict.
    /// </summary>
    /// <param name="replacedETag">The <c>eTag</c> of the stored record, or null to insert a new one.</param>
    Task<Result<IReadOnlyList<Guid>>> WriteAsync(
        WriteRecordRequest request,
        long? replacedETag,
        IReadOnlyList<InboundLinks> links,
        CancellationToken cancellationToken = default);

    /// <summary>The ids that the entity has a record with.</summary>
    Task<Result<IReadOnlyList<Guid>>> FindExistingAsync(
        string entitySchemaName, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>The records of the entity that link to one of the targets, ordered by id.</summary>
    Task<Result<IReadOnlyList<LinkHolder>>> FindLinkingAsync(
        string entitySchemaName,
        string linkName,
        IReadOnlyList<Guid> targetIds,
        CancellationToken cancellationToken = default);

    Task<Result> EnsureIndexAsync(
        string entitySchemaName, string linkName, bool isUnique, CancellationToken cancellationToken = default);
}