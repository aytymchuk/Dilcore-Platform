using Dilcore.Identity.Actors.Abstractions;
using Dilcore.Identity.Contracts.Permissions;
using Dilcore.Identity.Contracts.Register;
using UserDto = Dilcore.Identity.Contracts.Profile.UserDto;
using Dilcore.Identity.Core.Features.GetCurrent;
using Dilcore.Identity.Core.Features.GetPermissions;
using Dilcore.Identity.Core.Features.Register;
using Dilcore.Results.Extensions.Api;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace Dilcore.Identity.WebApi;

/// <summary>
/// HTTP endpoints for the Identity module.
/// </summary>
public static class EndpointExtensions
{
    /// <summary>
    /// Maps all Identity module endpoints.
    /// </summary>
    public static void MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/users")
            .WithTags("Users")
            .ExcludeFromMultiTenantResolution();

        MapRegisterEndpoint(group);
        MapGetCurrentEndpoint(group);
        MapGetPermissionsEndpoint(endpoints);
    }

    private static void MapRegisterEndpoint(RouteGroupBuilder group)
    {
        group.MapPost("/register", RegisterAsync)
            .WithName("RegisterUser")
            .AddValidationFilter<RegisterUserDto>()
            .Produces<UserDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> RegisterAsync(
        RegisterUserDto dto,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(dto.Email, dto.FirstName, dto.LastName);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailed)
        {
            return result.ToMinimalApiResult();
        }

        return HttpResults.Ok(ToUserDto(result.Value));
    }

    private static void MapGetCurrentEndpoint(RouteGroupBuilder group)
    {
        group.MapGet("/me", GetCurrentAsync)
            .WithName("GetCurrentUser")
            .Produces<UserDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> GetCurrentAsync(
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCurrentUserQuery(), cancellationToken);
        if (result.IsFailed)
        {
            return result.ToMinimalApiResult();
        }

        if (result.Value is null)
        {
            return HttpResults.NotFound();
        }

        return HttpResults.Ok(ToUserDto(result.Value));
    }

    // Outside the group, because permissions belong to the current tenant.
    private static void MapGetPermissionsEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/users/me/permissions", GetPermissionsAsync)
            .WithName("GetCurrentUserPermissions")
            .WithTags("Users")
            .RequireAuthorization()
            .Produces<UserPermissionsDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> GetPermissionsAsync(
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCurrentUserPermissionsQuery(), cancellationToken);
        if (result.IsFailed)
        {
            return result.ToMinimalApiResult();
        }

        return HttpResults.Ok(ToPermissionsDto(result.Value));
    }

    private static UserPermissionsDto ToPermissionsDto(CurrentUserPermissions current)
    {
        return new UserPermissionsDto { Tenant = current.Tenant, Permissions = [.. current.Permissions] };
    }

    private static UserDto ToUserDto(UserResponse userResponse)
    {
        return new UserDto(
            userResponse.Id,
            userResponse.Email,
            userResponse.FirstName,
            userResponse.LastName,
            userResponse.RegisteredAt);
    }
}