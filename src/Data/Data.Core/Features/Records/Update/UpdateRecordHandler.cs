using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MediatR.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Update;

public class UpdateRecordHandler : ICommandHandler<UpdateRecordCommand, JObject>
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly EntitySchemaContext _entity;
    private readonly UpdateRecordContext _context;

    private readonly RecordLinksContext _linksContext;
    private readonly RecordLinks _links;

    public UpdateRecordHandler(
        IGrainFactory grainFactory,
        ITenantContext tenant,
        EntitySchemaContext entity,
        UpdateRecordContext context,
        RecordLinksContext linksContext,
        RecordLinks links)
    {
        _linksContext = linksContext;
        _links = links;
        _grainFactory = grainFactory;
        _tenant = tenant;
        _entity = entity;
        _context = context;
    }

    public async Task<Result<JObject>> Handle(UpdateRecordCommand request, CancellationToken cancellationToken)
    {
        if (_entity.Schema is null || _context.Changes is null)
        {
            return Result.Fail<JObject>(new UnexpectedError("Record update context was not initialized."));
        }

        var updated = await UpdateAsync(_entity.Schema.SchemaName, request.Id, _context.Changes);

        var result = ToResult(request.Id, updated);
        if (result.IsFailed)
        {
            return result;
        }

        await _links.ReloadAsync(updated.ChangedRecords);
        await _links.AddReadableAsync(request.Id, result.Value, cancellationToken);
        return result;
    }

    private Task<UpdateRecordGrainResult> UpdateAsync(string schemaName, Guid id, ValidatedChanges changes)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");
        var grain = _grainFactory.GetGrain<IEntityDataGrain>(id, tenantName);

        return grain.UpdateAsync(new UpdateRecordGrainRequest
        {
            EntitySchemaName = schemaName,
            ETag = changes.ETag,
            Changes = changes.Data,
            Links = _linksContext.Inbound
        });
    }

    private static Result<JObject> ToResult(Guid id, UpdateRecordGrainResult updated)
    {
        if (updated.Record is { } record)
        {
            return Result.Ok(StoredRecordBody.Build(id, record));
        }

        if (updated.IsOutdated)
        {
            return Result.Fail<JObject>(RecordErrors.Outdated(id));
        }

        if (updated.Refusal is { } refusal)
        {
            return Result.Fail<JObject>(RecordErrors.Refused(refusal));
        }

        return Result.Fail<JObject>(RecordErrors.NotFound(id));
    }
}