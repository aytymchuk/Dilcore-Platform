using System.Globalization;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Create.Validation;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MediatR.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;

namespace Dilcore.Data.Core.Features.Records.Create;

public class CreateRecordHandler : ICommandHandler<CreateRecordCommand, CreatedRecord>
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly EntitySchemaContext _entity;
    private readonly CreateRecordContext _context;

    public CreateRecordHandler(
        IGrainFactory grainFactory, ITenantContext tenant, EntitySchemaContext entity, CreateRecordContext context)
    {
        _entity = entity;
        _grainFactory = grainFactory;
        _tenant = tenant;
        _context = context;
    }

    public async Task<Result<CreatedRecord>> Handle(CreateRecordCommand request, CancellationToken cancellationToken)
    {
        if (_entity.Schema is null || _context.ValidatedRecord is null)
        {
            return Result.Fail<CreatedRecord>(new UnexpectedError("Record creation context was not initialized."));
        }

        var schema = _entity.Schema;
        var validated = _context.ValidatedRecord;
        var stored = await CreateAsync(schema.SchemaName, validated);
        if (stored.Succeeded)
        {
            return Result.Ok(ToCreatedRecord(schema, validated, stored));
        }

        return Result.Fail<CreatedRecord>(new ConflictError($"A record with id '{validated.Id:D}' already exists."));
    }

    private Task<CreateRecordGrainResult> CreateAsync(string schemaName, ValidatedRecord validated)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");
        var grain = _grainFactory.GetGrain<IEntityDataGrain>(validated.Id, tenantName);

        return grain.CreateAsync(new CreateRecordGrainRequest { EntitySchemaName = schemaName, Record = validated.Data });
    }

    private static CreatedRecord ToCreatedRecord(
        EntityDefinitionGrainDto schema, ValidatedRecord validated, CreateRecordGrainResult stored)
    {
        var eTag = stored.ETag.ToString(CultureInfo.InvariantCulture);
        var body = RecordResponseBuilder.Build(
            validated.Id, eTag, stored.CreatedAt, stored.CreatedAt, stored.Record!, schema.Fields);

        return new CreatedRecord(schema.SchemaName, validated.Id, body);
    }
}