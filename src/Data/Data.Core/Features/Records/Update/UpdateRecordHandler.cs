using Dilcore.Data.Actors.Abstractions;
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

    public UpdateRecordHandler(
        IGrainFactory grainFactory, ITenantContext tenant, EntitySchemaContext entity, UpdateRecordContext context)
    {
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

        return ToResult(request.Id, updated);
    }

    private Task<UpdateRecordGrainResult> UpdateAsync(string schemaName, Guid id, ValidatedChanges changes)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");
        var grain = _grainFactory.GetGrain<IEntityDataGrain>(id, tenantName);

        return grain.UpdateAsync(new UpdateRecordGrainRequest
        {
            EntitySchemaName = schemaName,
            ETag = changes.ETag,
            Changes = changes.Data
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
            return Result.Fail<JObject>(new ConflictError($"Record '{id:D}' was changed since it was read."));
        }

        return Result.Fail<JObject>(new NotFoundError($"Record '{id:D}' was not found."));
    }
}