using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MediatR.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Get;

public class GetRecordHandler : IQueryHandler<GetRecordQuery, JObject>
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly EntitySchemaContext _entity;

    private readonly RecordLinks _links;

    public GetRecordHandler(
        IGrainFactory grainFactory, ITenantContext tenant, EntitySchemaContext entity, RecordLinks links)
    {
        _links = links;
        _grainFactory = grainFactory;
        _tenant = tenant;
        _entity = entity;
    }

    public async Task<Result<JObject>> Handle(GetRecordQuery request, CancellationToken cancellationToken)
    {
        if (_entity.Schema is null)
        {
            return Result.Fail<JObject>(new UnexpectedError("Entity schema was not loaded."));
        }

        var schema = _entity.Schema;
        if (await ReadAsync(schema.SchemaName, request.Id) is { } stored)
        {
            var body = StoredRecordBody.Build(request.Id, stored);
            return await _links.AddToAsync(request.Id, body, cancellationToken);
        }

        return Result.Fail<JObject>(RecordErrors.NotFound(request.Id));
    }

    private Task<RecordGrainResult?> ReadAsync(string schemaName, Guid id)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");

        return _grainFactory.GetGrain<IEntityDataGrain>(id, tenantName).GetAsync(schemaName);
    }
}