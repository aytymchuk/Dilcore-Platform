using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;

namespace Dilcore.Data.Core.Features.Records.Create.Behaviors;

public class LoadEntitySchemaBehavior : IPipelineBehavior<CreateRecordCommand, Result<CreatedRecord>>
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly CreateRecordContext _context;

    public LoadEntitySchemaBehavior(IGrainFactory grainFactory, ITenantContext tenant, CreateRecordContext context)
    {
        _grainFactory = grainFactory;
        _tenant = tenant;
        _context = context;
    }

    public async Task<Result<CreatedRecord>> Handle(
        CreateRecordCommand request,
        RequestHandlerDelegate<Result<CreatedRecord>> next,
        CancellationToken cancellationToken)
    {
        var entity = await LoadAsync(request.EntitySchemaName);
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

    private Task<EntityDefinitionGrainDto?> LoadAsync(string schemaName) =>
        _grainFactory.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenant.Id)).GetBySchemaNameAsync(schemaName);
}