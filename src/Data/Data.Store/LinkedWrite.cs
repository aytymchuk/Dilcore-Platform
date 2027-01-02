using Dilcore.Data.Core.Abstractions;
using Dilcore.Domain.Abstractions;
using Dilcore.Results.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store;

/// <summary>One transaction: a record, and the records that have to link to it.</summary>
internal class LinkedWrite
{
    private readonly IMongoCollection<BsonDocument> _records;
    private readonly IClientSessionHandle _session;
    private readonly WriteRecordRequest _request;
    private readonly List<Guid> _changed = [];

    public LinkedWrite(
        IMongoCollection<BsonDocument> records, IClientSessionHandle session, WriteRecordRequest request)
    {
        _records = records;
        _session = session;
        _request = request;
    }

    public async Task<IReadOnlyList<Guid>> RunAsync(
        BsonDocument document, long? replacedETag, IReadOnlyList<InboundLinks> links, CancellationToken ct)
    {
        // A one-to-one link of the record itself may still be held by a record that the write unlinks.
        foreach (var inbound in links)
        {
            await ReleaseOthersAsync(inbound, ct);
        }

        await WriteRecordAsync(document, replacedETag, ct);
        foreach (var inbound in links)
        {
            await ApplyAsync(inbound, ct);
        }

        return _changed;
    }

    private Task WriteRecordAsync(BsonDocument document, long? replacedETag, CancellationToken ct) =>
        replacedETag is { } eTag ? ReplaceAsync(document, eTag, ct) : InsertAsync(document, ct);

    private async Task ReplaceAsync(BsonDocument document, long eTag, CancellationToken ct)
    {
        var filter = RecordFilters.ByVersion(_request.Id, eTag);
        var replaced = await _records.ReplaceOneAsync(_session, filter, document, cancellationToken: ct);
        if (replaced.MatchedCount == 0)
        {
            throw Refused(new ConflictError("The record was changed since it was read."));
        }
    }

    private async Task InsertAsync(BsonDocument document, CancellationToken ct)
    {
        var claims = Collection(DataStorageNames.RecordIdsCollectionName);
        var filter = RecordIdClaims.Filter(_request.EntitySchemaName, _request.Id);
        var claim = RecordIdClaims.Claim(_request.Id);
        var upsert = new UpdateOptions { IsUpsert = true };
        await claims.UpdateOneAsync(_session, filter, claim, upsert, ct);
        await _records.InsertOneAsync(_session, document, cancellationToken: ct);
    }

    // The record itself is left for later: changing its eTag now would refuse the write of it.
    private async Task ReleaseOthersAsync(InboundLinks inbound, CancellationToken ct)
    {
        var holders = Collection(inbound.EntitySchemaName);
        var current = await FindHoldersAsync(holders, inbound, ct);
        await UnlinkAsync(holders, inbound, current.Where(IsOther), ct);

        bool IsOther(BsonDocument document) => IdOf(document) != _request.Id;
    }

    // The records left out are unlinked first, so that a one-to-one link is free for the new holder.
    private async Task ApplyAsync(InboundLinks inbound, CancellationToken ct)
    {
        var holders = Collection(inbound.EntitySchemaName);
        var current = await FindHoldersAsync(holders, inbound, ct);
        await UnlinkAsync(holders, inbound, current, ct);

        var held = current.Select(IdOf).ToHashSet();
        foreach (var id in inbound.Ids.Where(IsNew))
        {
            await LinkAsync(holders, inbound, id, ct);
        }

        bool IsNew(Guid id) => held.Contains(id) is false;
    }

    private Task<List<BsonDocument>> FindHoldersAsync(
        IMongoCollection<BsonDocument> holders, InboundLinks inbound, CancellationToken ct) =>
        holders.Find(_session, RecordFilters.LinkingTo(inbound.LinkName, [_request.Id])).ToListAsync(ct);

    private async Task UnlinkAsync(
        IMongoCollection<BsonDocument> holders,
        InboundLinks inbound,
        IEnumerable<BsonDocument> documents,
        CancellationToken ct)
    {
        foreach (var document in documents.Where(IsLeftOut))
        {
            await SetLinkAsync(holders, document, inbound.LinkName, BsonNull.Value, ct);
        }

        bool IsLeftOut(BsonDocument document) => inbound.Ids.Contains(IdOf(document)) is false;
    }

    private async Task LinkAsync(
        IMongoCollection<BsonDocument> holders, InboundLinks inbound, Guid id, CancellationToken ct)
    {
        var document = await holders.Find(_session, RecordFilters.ById(id)).FirstOrDefaultAsync(ct)
            ?? throw Refused(new LinkMissingError(inbound.Field, id));
        if (await IsLinkedElsewhereAsync(document, inbound.LinkName, ct))
        {
            throw Refused(new LinkTakenError(inbound.Field));
        }

        await SetLinkAsync(holders, document, inbound.LinkName, RecordFilters.Uuid(_request.Id), ct);
    }

    // A link to a record that was deleted does not hold the record.
    private async Task<bool> IsLinkedElsewhereAsync(BsonDocument document, string linkName, CancellationToken ct)
    {
        if (document.GetValue(linkName, BsonNull.Value) is BsonBinaryData link)
        {
            var target = link.ToGuid(GuidRepresentation.Standard);
            return target != _request.Id
                && await _records.Find(_session, RecordFilters.ById(target)).AnyAsync(ct);
        }

        return false;
    }

    private async Task SetLinkAsync(
        IMongoCollection<BsonDocument> holders,
        BsonDocument document,
        string linkName,
        BsonValue value,
        CancellationToken ct)
    {
        var id = IdOf(document);
        var read = document[SystemFieldNames.ETag].ToInt64();
        var written = new DateTimeOffset(_request.UpdatedAt.UtcDateTime).ToUnixTimeMilliseconds();
        var update = Builders<BsonDocument>.Update
            .Set(linkName, value)
            .Set(SystemFieldNames.ETag, new BsonInt64(Math.Max(written, read + 1)))
            .Set(SystemFieldNames.UpdatedAt, new BsonDateTime(_request.UpdatedAt.UtcDateTime));
        await holders.UpdateOneAsync(_session, RecordFilters.ByVersion(id, read), update, cancellationToken: ct);
        _changed.Add(id);
    }

    private IMongoCollection<BsonDocument> Collection(string name) =>
        _records.Database.GetCollection<BsonDocument>(DataStorageNames.CollectionName(name));

    private static Guid IdOf(BsonDocument document) =>
        document[RecordDocumentFields.Id].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard);

    private static LinkRefusedException Refused(FluentResults.IError error) => new(error);
}