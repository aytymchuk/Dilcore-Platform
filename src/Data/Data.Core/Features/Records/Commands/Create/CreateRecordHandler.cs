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
        var write = new CreateRecordGrainRequest { DataJson = validated.Data.ToString(Formatting.None) };
        var stored = await grain.CreateAsync(write);
        if (stored.Succeeded)
        {
            return Result.Ok(ToCreatedRecord(schema, validated, stored));
        }

        return Result.Fail<CreatedRecord>(new ConflictError($"A record with id '{validated.Id:D}' already exists."));
    }

    private static CreatedRecord ToCreatedRecord(
        EntityDefinitionGrainDto schema, ValidatedRecord validated, CreateRecordGrainResult stored)
    {
        var eTag = stored.ETag.ToString(CultureInfo.InvariantCulture);
        var body = RecordResponseBuilder.Build(validated.Id, eTag, stored.CreatedAt, validated.Data, schema.Fields);

        return new CreatedRecord(schema.SchemaName, validated.Id, body);
    }
}