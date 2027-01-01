using System.Globalization;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Actors.Abstractions;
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

    public GetRecordHandler(IGrainFactory grainFactory, ITenantContext tenant, EntitySchemaContext entity)
    {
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
            return Result.Ok(ToBody(schema, request.Id, stored));
        }

        return Result.Fail<JObject>(new NotFoundError($"Record '{request.Id:D}' was not found."));
    }

    private Task<RecordGrainResult?> ReadAsync(string schemaName, Guid id)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");

        return _grainFactory.GetGrain<IEntityDataGrain>(id, tenantName).GetAsync(schemaName);
    }

    private static JObject ToBody(EntityDefinitionGrainDto schema, Guid id, RecordGrainResult stored) =>
        RecordResponseBuilder.Build(
            id,
            stored.ETag.ToString(CultureInfo.InvariantCulture),
            stored.CreatedAt,
            stored.UpdatedAt,
            stored.Record,
            schema.Fields);
}