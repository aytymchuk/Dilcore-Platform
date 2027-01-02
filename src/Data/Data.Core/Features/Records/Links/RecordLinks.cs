using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using FluentResults;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>Finishes the answer of a record request with its relationship fields.</summary>
public class RecordLinks
{
    private readonly RelationshipFieldsReader _fields;
    private readonly IRecordLinkRepository _repository;
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly ILogger<RecordLinks> _logger;

    public RecordLinks(
        RelationshipFieldsReader fields,
        IRecordLinkRepository repository,
        IGrainFactory grainFactory,
        ITenantContext tenant,
        ILogger<RecordLinks> logger)
    {
        _logger = logger;
        _fields = fields;
        _repository = repository;
        _grainFactory = grainFactory;
        _tenant = tenant;
    }

    /// <summary>A stored link without a value is null. The other side is read from the related records.</summary>
    public async Task<Result<JObject>> AddToAsync(Guid id, JObject body, CancellationToken cancellationToken)
    {
        var result = Result.Ok(body);
        var fields = new Queue<RelationshipFieldGrainDto>(await _fields.ReadAsync());
        while (result.IsSuccess && fields.TryDequeue(out var field))
        {
            result = await AddAsync(id, body, field, cancellationToken);
        }

        return result;
    }

    /// <summary>
    /// For a write that is already saved: a relationship field that cannot be read is left out, so that the answer
    /// still has the id and the eTag of the record.
    /// </summary>
    public async Task AddReadableAsync(Guid id, JObject body, CancellationToken cancellationToken)
    {
        foreach (var field in await _fields.ReadAsync())
        {
            await TryAddAsync(id, body, field, cancellationToken);
        }
    }

    /// <summary>The grains of the records that a write changed forget what they hold.</summary>
    public async Task ReloadAsync(IReadOnlyList<Guid> changed)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");
        await Task.WhenAll(changed.Select(ReloadOneAsync));

        Task ReloadOneAsync(Guid id) => TryReloadAsync(id, tenantName);
    }

    // The write is already saved. A failure here would make the client repeat it, which can store a record twice.
    private async Task TryReloadAsync(Guid id, string tenantName)
    {
        try
        {
            await _grainFactory.GetGrain<IEntityDataGrain>(id, tenantName).ReloadAsync();
        }
        catch (Exception exception)
        {
            _logger.LogRecordReloadFailure(exception, id);
        }
    }

    private async Task TryAddAsync(
        Guid id, JObject body, RelationshipFieldGrainDto field, CancellationToken cancellationToken)
    {
        try
        {
            var added = await AddAsync(id, body, field, cancellationToken);
            LogIfLeftOut(added, id, field.Name);
        }
        catch (Exception exception)
        {
            _logger.LogRecordLinkLeftOut(exception, id, field.Name);
        }
    }

    private void LogIfLeftOut(Result<JObject> added, Guid id, string name)
    {
        if (added.IsFailed)
        {
            _logger.LogRecordLinkLeftOut(null, id, name);
        }
    }

    private async Task<Result<JObject>> AddAsync(
        Guid id, JObject body, RelationshipFieldGrainDto field, CancellationToken cancellationToken)
    {
        if (field.IsStored)
        {
            body[field.Name] ??= JValue.CreateNull();
            return Result.Ok(body);
        }

        var holders = await _repository.FindLinkingAsync(
            field.RelatedEntitySchemaName, field.CounterpartName!, [id], cancellationToken);
        if (holders.IsFailed)
        {
            return holders.ToResult<JObject>();
        }

        body[field.Name] = ToValue(field, holders.Value);
        return Result.Ok(body);
    }

    // A "many" field without records is null, like a single one.
    private static JToken ToValue(RelationshipFieldGrainDto field, IReadOnlyList<LinkHolder> holders)
    {
        if (holders.Count == 0)
        {
            return JValue.CreateNull();
        }

        return field.IsMany ? new JArray(holders.Select(ToId)) : new JValue(ToId(holders[0]));
    }

    private static string ToId(LinkHolder holder) => holder.Id.ToString("D");
}