using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Create.Validation;
using Dilcore.Data.Core.Features.Records.Links;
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

    private readonly RecordLinksContext _linksContext;
    private readonly RecordLinks _links;

    public CreateRecordHandler(
        IGrainFactory grainFactory,
        ITenantContext tenant,
        EntitySchemaContext entity,
        CreateRecordContext context,
        RecordLinksContext linksContext,
        RecordLinks links)
    {
        _linksContext = linksContext;
        _links = links;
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
            return await CompleteAsync(schema.SchemaName, validated.Id, stored, cancellationToken);
        }

        return Result.Fail<CreatedRecord>(Refusal(validated.Id, stored));
    }

    private async Task<Result<CreatedRecord>> CompleteAsync(
        string schemaName, Guid id, CreateRecordGrainResult stored, CancellationToken cancellationToken)
    {
        await _links.ReloadAsync(stored.ChangedRecords);
        var created = ToCreatedRecord(schemaName, id, stored);
        var completed = await _links.AddToAsync(id, created.Body, cancellationToken);

        return completed.IsSuccess ? Result.Ok(created) : completed.ToResult<CreatedRecord>();
    }

    private static AppError Refusal(Guid id, CreateRecordGrainResult stored) =>
        stored.Refusal is { } refusal
            ? RecordErrors.Refused(refusal)
            : new ConflictError($"A record with id '{id:D}' already exists.");

    private Task<CreateRecordGrainResult> CreateAsync(string schemaName, ValidatedRecord validated)
    {
        var tenantName = _tenant.Name ?? throw new TenantNotResolvedException("Tenant name is required.");
        var grain = _grainFactory.GetGrain<IEntityDataGrain>(validated.Id, tenantName);

        return grain.CreateAsync(new CreateRecordGrainRequest
        {
            EntitySchemaName = schemaName,
            Record = validated.Data,
            Links = _linksContext.Inbound
        });
    }

    // A new record has not been updated, so both times are the time of creation.
    private static CreatedRecord ToCreatedRecord(string schemaName, Guid id, CreateRecordGrainResult stored)
    {
        var record = new RecordGrainResult
        {
            ETag = stored.ETag,
            CreatedAt = stored.CreatedAt,
            UpdatedAt = stored.CreatedAt,
            Record = stored.Record!
        };

        return new CreatedRecord(schemaName, id, StoredRecordBody.Build(id, record));
    }
}