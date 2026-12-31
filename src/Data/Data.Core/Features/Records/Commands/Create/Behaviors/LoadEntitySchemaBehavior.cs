using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Behaviors;

public class LoadEntitySchemaBehavior : IPipelineBehavior<CreateRecordCommand, Result<CreatedRecord>>
{
    private readonly RecordGrainAccessor _grains;
    private readonly CreateRecordContext _context;

    public LoadEntitySchemaBehavior(RecordGrainAccessor grains, CreateRecordContext context)
    {
        _grains = grains;
        _context = context;
    }

    public async Task<Result<CreatedRecord>> Handle(
        CreateRecordCommand request,
        RequestHandlerDelegate<Result<CreatedRecord>> next,
        CancellationToken cancellationToken)
    {
        var entity = await _grains.GetEntitySchema().GetBySchemaNameAsync(request.EntitySchemaName);
        if (entity is null)
        {
            return Result.Fail<CreatedRecord>(new NotFoundError($"Entity '{request.EntitySchemaName}' was not found."));
        }

        if (entity.IsAbstract)
        {
            return Result.Fail<CreatedRecord>(
                new ValidationError($"Cannot create a record of abstract entity '{entity.SchemaName}'."));
        }

        _context.Schema = entity;
        return await next(cancellationToken);
    }
}