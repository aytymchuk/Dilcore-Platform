using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MediatR.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.Results.Abstractions;
using FluentResults;

namespace Dilcore.Data.Core.Features.Records.Delete;

public class DeleteRecordHandler : ICommandHandler<DeleteRecordCommand, Guid>
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly EntitySchemaContext _entity;

    public DeleteRecordHandler(IGrainFactory grainFactory, ITenantContext tenant, EntitySchemaContext entity)
    {
        _grainFactory = grainFactory;
        _tenant = tenant;
        _entity = entity;
    }

    public async Task<Result<Guid>> Handle(DeleteRecordCommand request, CancellationToken cancellationToken)
    {
        if (_entity.Schema is null)
        {
            return Result.Fail<Guid>(new UnexpectedError("Entity schema was not loaded."));
        }

        var errors = new List<ValidationError>();
        var eTag = RecordETagReader.Read(request.ETag, errors);
        if (errors.Count > 0)
        {
            return Result.Fail<Guid>(errors);
        }

        var deleted = await DeleteAsync(_entity.Schema.SchemaName, request.Id, eTag);
        return ToResult(request.Id, deleted);
    }

    private Task<DeleteRecordGrainResult> DeleteAsync(string schemaName, Guid id, long eTag)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");

        return _grainFactory.GetGrain<IEntityDataGrain>(id, tenantName).DeleteAsync(schemaName, eTag);
    }

    private static Result<Guid> ToResult(Guid id, DeleteRecordGrainResult deleted)
    {
        if (deleted.IsDeleted)
        {
            return Result.Ok(id);
        }

        if (deleted.IsOutdated)
        {
            return Result.Fail<Guid>(RecordErrors.Outdated(id));
        }

        return Result.Fail<Guid>(RecordErrors.NotFound(id));
    }
}