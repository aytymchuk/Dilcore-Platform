using System.Globalization;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Commands.Create.Validation;
using Dilcore.MediatR.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Newtonsoft.Json;

namespace Dilcore.Data.Core.Features.Records.Commands.Create;

public class CreateRecordHandler : ICommandHandler<CreateRecordCommand, CreatedRecord>
{
    private readonly RecordGrainAccessor _grains;
    private readonly CreateRecordContext _context;

    public CreateRecordHandler(RecordGrainAccessor grains, CreateRecordContext context)
    {
        _grains = grains;
        _context = context;
    }

    public async Task<Result<CreatedRecord>> Handle(CreateRecordCommand request, CancellationToken cancellationToken)
    {
        if (_context.Schema is null || _context.ValidatedRecord is null)
        {
            return Result.Fail<CreatedRecord>(new UnexpectedError("Record creation context was not initialized."));
        }

        var schema = _context.Schema;
        var validated = _context.ValidatedRecord;
        var grain = _grains.GetEntityData(schema.SchemaName, validated.Id);
        var grainResult = await grain.CreateAsync(BuildRequest(schema, validated));

        return MapGrainResult(schema, validated.Id, grainResult);
    }

    private static CreateRecordGrainRequest BuildRequest(EntitySchemaGrainDto schema, ValidatedRecord validated) =>
        new()
        {
            DataJson = validated.Data.ToString(Formatting.None),
            Fields = RecordFieldSchemaMapper.MapAll(schema.Fields)
        };

    private static Result<CreatedRecord> MapGrainResult(EntitySchemaGrainDto schema, Guid requestedId, CreateRecordGrainResult result)
    {
        if (result.ErrorCode == CreateRecordGrainResult.AlreadyExistsCode)
        {
            return Result.Fail<CreatedRecord>(new ConflictError($"A record with id '{requestedId:D}' already exists."));
        }

        if (result is { Succeeded: true, DataJson: { } dataJson })
        {
            return Result.Ok(ToCreatedRecord(schema, result, dataJson));
        }

        return Result.Fail<CreatedRecord>(new UnexpectedError("Failed to create record."));
    }

    private static CreatedRecord ToCreatedRecord(EntitySchemaGrainDto schema, CreateRecordGrainResult result, string dataJson)
    {
        var eTag = result.ETag.ToString(CultureInfo.InvariantCulture);
        var json = RecordResponseBuilder.Build(result.Id, eTag, result.CreatedAt, result.UpdatedAt, dataJson, schema.Fields);

        return new CreatedRecord(schema.SchemaName, result.Id, json);
    }
}