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
        var schemaResult = await _grains.GetEntitySchema().GetBySchemaNameAsync(request.EntitySchemaName);
        var error = ValidateSchema(request.EntitySchemaName, schemaResult);
        if (error is null)
        {
            _context.Schema = schemaResult.Entity;
            return await next(cancellationToken);
        }

        return Result.Fail<CreatedRecord>(error);
    }

    private static AppError? ValidateSchema(string requestedName, EntitySchemaGrainResult result)
    {
        if (result.Status == EntitySchemaGrainStatus.NotFound)
        {
            return new NotFoundError($"Entity '{requestedName}' was not found.");
        }

        if (result is { IsFound: true, Entity: { } entity })
        {
            return RefuseAbstract(entity);
        }

        return new UnexpectedError("Failed to load entity schema.");
    }

    private static ValidationError? RefuseAbstract(EntitySchemaGrainDto entity) =>
        entity.IsAbstract
            ? new ValidationError($"Cannot create a record of abstract entity '{entity.SchemaName}'.")
            : null;
}