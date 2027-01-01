using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;

namespace Dilcore.Data.Core.Features.Records.Shared;

public class LoadEntitySchemaBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IEntityRecordRequest
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly EntitySchemaContext _context;

    public LoadEntitySchemaBehavior(IGrainFactory grainFactory, ITenantContext tenant, EntitySchemaContext context)
    {
        _grainFactory = grainFactory;
        _tenant = tenant;
        _context = context;
    }

    public async Task<Result<TResponse>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<TResponse>> next,
        CancellationToken cancellationToken)
    {
        var entity = await LoadAsync(request.EntitySchemaName);
        if (entity is null)
        {
            return Result.Fail<TResponse>(new NotFoundError($"Entity '{request.EntitySchemaName}' was not found."));
        }

        _context.Schema = entity;
        return await next(cancellationToken);
    }

    private Task<EntityDefinitionGrainDto?> LoadAsync(string schemaName) =>
        _grainFactory.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenant.Id)).GetBySchemaNameAsync(schemaName);
}