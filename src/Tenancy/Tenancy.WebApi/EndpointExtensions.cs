using Dilcore.FluentValidation.Extensions.MinimalApi;
using Dilcore.Results.Extensions.Api;
using Dilcore.Tenancy.Core.Features.Create;
using Dilcore.Tenancy.Core.Features.Get;
using Dilcore.Tenancy.Core.Features.GetList;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ContractTenantDto = Dilcore.Tenancy.Contracts.Tenants.TenantDto;
using CreateTenantDto = Dilcore.Tenancy.Contracts.Tenants.Create.CreateTenantDto;

namespace Dilcore.Tenancy.WebApi;

/// <summary>
/// HTTP endpoints for the Tenancy module.
/// </summary>
public static class EndpointExtensions
{
    /// <summary>
    /// Maps all Tenancy module endpoints.
    /// </summary>
    public static void MapTenancyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/tenants")
            .WithTags("Tenants")
            .RequireAuthorization();

        MapCreateEndpoint(group);
        MapListEndpoint(group);
        MapCurrentEndpoint(group);
    }

    private static void MapCreateEndpoint(RouteGroupBuilder group)
    {
        group.MapPost("/", CreateAsync)
            .WithName("CreateTenant")
            .Produces<ContractTenantDto>()
            .AddValidationFilter<CreateTenantDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ExcludeFromMultiTenantResolution();
    }

    private static async Task<IResult> CreateAsync(
        CreateTenantDto request,
        IMediator mediator,
        AutoMapper.IMapper mapper,
        CancellationToken cancellationToken)
    {
        var command = new CreateTenantCommand(request.Name, request.Description);
        var result = await mediator.Send(command, cancellationToken);
        return result
            .Map(mapper.Map<ContractTenantDto>)
            .ToMinimalApiResult(CreateCreatedResult);
    }

    private static void MapListEndpoint(RouteGroupBuilder group)
    {
        group.MapGet("/", ListAsync)
            .WithName("GetTenantsList")
            .Produces<IEnumerable<ContractTenantDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ExcludeFromMultiTenantResolution();
    }

    private static async Task<IResult> ListAsync(
        IMediator mediator,
        AutoMapper.IMapper mapper,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetTenantsListQuery(), cancellationToken);
        return result.Map(MapTenantList).ToMinimalApiResult();

        IEnumerable<ContractTenantDto> MapTenantList(IReadOnlyList<Dilcore.Tenancy.Domain.Tenant> tenants) =>
            mapper.Map<IEnumerable<ContractTenantDto>>(tenants);
    }

    private static void MapCurrentEndpoint(RouteGroupBuilder group)
    {
        group.MapGet("/current", GetCurrentAsync)
            .WithName("GetCurrentTenant")
            .Produces<ContractTenantDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> GetCurrentAsync(
        IMediator mediator,
        AutoMapper.IMapper mapper,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetTenantQuery(), cancellationToken);
        return result.Map(MapTenant).ToMinimalApiResult();

        ContractTenantDto MapTenant(Dilcore.Tenancy.Domain.Tenant tenant) =>
            mapper.Map<ContractTenantDto>(tenant);
    }

    private static IResult CreateCreatedResult(ContractTenantDto tenant) =>
        Microsoft.AspNetCore.Http.Results.Created("/tenants/current", tenant);
}
