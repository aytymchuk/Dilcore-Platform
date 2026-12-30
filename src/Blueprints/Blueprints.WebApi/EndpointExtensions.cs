using AutoMapper;
using Dilcore.Authentication.Abstractions;
using Dilcore.Authentication.Http.Extensions;
using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetTags;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.RemoveReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;
using Dilcore.FluentValidation.Extensions.MinimalApi;
using Dilcore.Results.Extensions.Api;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Dilcore.Blueprints.WebApi;

public static class EndpointExtensions
{
    public static void MapBlueprintsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/blueprints")
            .WithTags("Blueprints")
            .RequireAuthorization();

        var entities = group.MapGroup("/entity-definitions");
        MapListEndpoint(entities);
        MapTagsEndpoint(entities);
        MapGetEndpoint(entities);
        MapCreateEndpoint(entities);
        MapUpdateEndpoint(entities);
        MapDeleteEndpoint(entities);
        MapAddReferenceEndpoint(entities);
        MapRemoveReferenceEndpoint(entities);
        MapUpdateReferenceEndpoint(entities);
    }

    private static void MapListEndpoint(RouteGroupBuilder entities)
    {
        entities.MapGet("/", ListAsync)
            .WithName("GetEntityDefinitions")
            .Produces<PagedResult<EntityDefinitionDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> ListAsync(
        int? skip,
        int? take,
        string? search,
        bool? isAbstract,
        string? tags,
        IMediator mediator,
        IMapper mapper,
        CancellationToken ct)
    {
        var pagingError = ValidatePaging(skip, take);
        if (pagingError is not null)
        {
            return pagingError;
        }

        var query = CreateListQuery(skip, take, search, isAbstract, tags);
        return await SendListAsync(query, mediator, mapper, ct);
    }

    private static async Task<IResult> SendListAsync(
        GetEntityDefinitionsQuery query,
        IMediator mediator,
        IMapper mapper,
        CancellationToken ct)
    {
        var result = await mediator.Send(query, ct);
        return result.Map(MapPagedDto).ToMinimalApiResult();

        PagedResult<EntityDefinitionDto> MapPagedDto(PagedEntityDefinitions paged) => ToPagedDto(paged, mapper);
    }

    private static IResult? ValidatePaging(int? skip, int? take)
    {
        const int maxTake = 100;
        var effectiveSkip = skip ?? 0;
        var effectiveTake = take ?? 20;

        if (effectiveSkip < 0)
        {
            return Microsoft.AspNetCore.Http.Results.BadRequest(
                new { field = "skip", error = "Must be >= 0." });
        }

        if (effectiveTake < 1 || effectiveTake > maxTake)
        {
            return Microsoft.AspNetCore.Http.Results.BadRequest(
                new { field = "take", error = $"Must be between 1 and {maxTake}." });
        }

        return null;
    }

    private static GetEntityDefinitionsQuery CreateListQuery(
        int? skip,
        int? take,
        string? search,
        bool? isAbstract,
        string? tags)
    {
        return new GetEntityDefinitionsQuery
        {
            Skip = skip ?? 0,
            Take = take ?? 20,
            SearchTerm = search,
            IsAbstract = isAbstract,
            Tags = ParseTags(tags)
        };
    }

    private static List<string>? ParseTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags))
        {
            return null;
        }

        return tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }

    private static PagedResult<EntityDefinitionDto> ToPagedDto(PagedEntityDefinitions paged, IMapper mapper)
    {
        return new PagedResult<EntityDefinitionDto>
        {
            Items = mapper.Map<List<EntityDefinitionDto>>(paged.Items),
            TotalCount = paged.TotalCount
        };
    }

    private static void MapTagsEndpoint(RouteGroupBuilder entities)
    {
        entities.MapGet("/tags", GetTagsAsync)
            .WithName("GetEntityTags")
            .Produces<EntityTagsDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> GetTagsAsync(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetEntityTagsQuery(), ct);
        return result.Map(ToTagsDto).ToMinimalApiResult();
    }

    private static EntityTagsDto ToTagsDto(IReadOnlyList<string> tags) => new() { Tags = tags.ToList() };

    private static void MapGetEndpoint(RouteGroupBuilder entities)
    {
        entities.MapGet("/{id:guid}", GetAsync)
        .WithName("GetEntityDefinition")
        .Produces<EntityDefinitionDto>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        IMediator mediator,
        IMapper mapper,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetEntityDefinitionQuery(id), ct);
        return result
            .Map(mapper.Map<EntityDefinitionDto>)
            .ToMinimalApiResult();
    }

    private static void MapCreateEndpoint(RouteGroupBuilder entities)
    {
        entities.MapPost("/", CreateAsync)
            .WithName("CreateEntityDefinition")
            .RequirePermission(Permissions.WorkspaceBlueprintsManage)
            .Produces<EntityDefinitionDto>(StatusCodes.Status201Created)
            .AddValidationFilter<CreateEntityDefinitionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> CreateAsync(
        CreateEntityDefinitionDto request,
        IMediator mediator,
        IMapper mapper,
        CancellationToken ct)
    {
        var command = mapper.Map<CreateEntityDefinitionCommand>(request);
        var result = await mediator.Send(command, ct);
        return result
            .Map(mapper.Map<EntityDefinitionDto>)
            .ToMinimalApiResult(CreateCreatedResult);
    }

    private static void MapUpdateEndpoint(RouteGroupBuilder entities)
    {
        entities.MapPut("/{id:guid}", UpdateAsync)
        .WithName("UpdateEntityDefinition")
        .RequirePermission(Permissions.WorkspaceBlueprintsManage)
        .Produces<EntityDefinitionDto>()
        .AddValidationFilter<UpdateEntityDefinitionDto>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateEntityDefinitionDto request,
        IMediator mediator,
        IMapper mapper,
        CancellationToken ct)
    {
        var command = mapper.Map<UpdateEntityDefinitionCommand>(request) with { Id = id };
        var result = await mediator.Send(command, ct);
        return result.Map(mapper.Map<EntityDefinitionDto>).ToMinimalApiResult();
    }

    private static void MapDeleteEndpoint(RouteGroupBuilder entities)
    {
        entities.MapDelete("/{id:guid}", DeleteAsync)
        .WithName("DeleteEntityDefinition")
        .RequirePermission(Permissions.WorkspaceBlueprintsManage)
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteEntityDefinitionCommand(id), ct);
        return result.ToMinimalApiResult();
    }

    private static void MapAddReferenceEndpoint(RouteGroupBuilder entities)
    {
        entities.MapPost("/{id:guid}/references", AddReferenceAsync)
        .WithName("AddEntityDefinitionReference")
        .RequirePermission(Permissions.WorkspaceBlueprintsManage)
        .Produces<EntityDefinitionDto>(StatusCodes.Status201Created)
        .AddValidationFilter<CreateEntityReferenceDto>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> AddReferenceAsync(
        Guid id,
        CreateEntityReferenceDto request,
        IMediator mediator,
        IMapper mapper,
        CancellationToken ct)
    {
        var command = mapper.Map<AddEntityReferenceCommand>(request) with { EntityDefinitionId = id };
        var result = await mediator.Send(command, ct);
        return result
            .Map(mapper.Map<EntityDefinitionDto>)
            .ToMinimalApiResult(CreateCreatedResult);
    }

    private static void MapRemoveReferenceEndpoint(RouteGroupBuilder entities)
    {
        entities.MapDelete("/{id:guid}/references/{schemaName}", RemoveReferenceAsync)
        .WithName("RemoveEntityDefinitionReference")
        .RequirePermission(Permissions.WorkspaceBlueprintsManage)
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> RemoveReferenceAsync(
        Guid id,
        string schemaName,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new RemoveEntityReferenceCommand(id, schemaName), ct);
        return result.ToMinimalApiResult();
    }

    private static void MapUpdateReferenceEndpoint(RouteGroupBuilder entities)
    {
        entities.MapPut("/{id:guid}/references/{schemaName}", UpdateReferenceAsync)
        .WithName("UpdateEntityDefinitionReference")
        .RequirePermission(Permissions.WorkspaceBlueprintsManage)
        .Produces<EntityDefinitionDto>()
        .AddValidationFilter<UpdateEntityReferenceDto>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> UpdateReferenceAsync(
        Guid id,
        string schemaName,
        UpdateEntityReferenceDto request,
        IMediator mediator,
        IMapper mapper,
        CancellationToken ct)
    {
        var command = mapper.Map<UpdateEntityReferenceCommand>(request) with
        {
            EntityDefinitionId = id,
            SchemaName = schemaName
        };
        var result = await mediator.Send(command, ct);
        return result.Map(mapper.Map<EntityDefinitionDto>).ToMinimalApiResult();
    }

    private static IResult CreateCreatedResult(EntityDefinitionDto dto) =>
        Microsoft.AspNetCore.Http.Results.Created($"/blueprints/entity-definitions/{dto.Id}", dto);
}