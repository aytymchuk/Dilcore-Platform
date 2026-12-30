using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;
using Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;
using Dilcore.WebApp.Bff.Features.Blueprints.DeleteEntity;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;
using Dilcore.WebApp.Bff.Features.Blueprints.ListBases;
using Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;
using Dilcore.WebApp.Bff.Features.Blueprints.ListTags;
using Dilcore.WebApp.Bff.Features.Blueprints.RemoveRelationship;
using Dilcore.WebApp.Bff.Features.Blueprints.UpdateEntity;
using Dilcore.WebApp.Bff.Features.Blueprints.UpdateRelationship;
using Dilcore.WebApp.Bff.Features.Identity.GetPermissions;
using Dilcore.WebApp.Bff.Features.Identity.GetProfile;
using Dilcore.WebApp.Bff.Features.Identity.Login;
using Dilcore.WebApp.Bff.Features.Identity.Logout;
using Dilcore.WebApp.Bff.Features.Identity.Register;
using Dilcore.WebApp.Bff.Features.Identity.Session;
using Dilcore.WebApp.Bff.Features.Tenancy.CreateWorkspace;
using Dilcore.WebApp.Bff.Features.Tenancy.GetWorkspace;
using Dilcore.WebApp.Bff.Features.Tenancy.ListWorkspaces;
using Dilcore.WebApp.Bff.Features.Tenancy.UpdateWorkspace;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class EndpointExtensions
{
    public static void MapBffEndpoints(this IEndpointRouteBuilder endpoints)
    {
        MapSignInEndpoints(endpoints);
        MapAppEndpoints(endpoints);
    }

    // Visited by the browser itself, so they cannot ask for the app's headers.
    private static void MapSignInEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(RouteConstants.Login, LoginEndpoint.HandleAsync)
            .AddEndpointFilter(new SpaOnlyFilter(SpaRequestRules.IsAppOrDirectNavigation));

        endpoints.MapGet(RouteConstants.Logout, LogoutEndpoint.HandleAsync)
            .AddEndpointFilter(new SpaOnlyFilter(SpaRequestRules.IsAppNavigation));
    }

    // Everything the app fetches goes into this group, so that a new endpoint cannot miss the check.
    private static void MapAppEndpoints(IEndpointRouteBuilder endpoints)
    {
        var app = endpoints.MapGroup(RouteConstants.BffGroup);
        app.AddEndpointFilter(new SpaOnlyFilter(SpaRequestRules.IsAppFetch));
        app.MapGet(RouteConstants.Session, SessionEndpoint.HandleAsync);

        var api = app.MapGroup(string.Empty);
        api.AddEndpointFilter(new SignedInFilter());
        api.AddEndpointFilter<ApiAddressFilter>();
        MapUserEndpoints(api);
        MapWorkspaceEndpoints(api);
    }

    private static void MapUserEndpoints(IEndpointRouteBuilder api)
    {
        api.MapGet(RouteConstants.Profile, GetProfileEndpoint.HandleAsync);
        api.MapPost(RouteConstants.Profile, RegisterEndpoint.HandleAsync);
        api.MapGet(RouteConstants.Workspaces, ListWorkspacesEndpoint.HandleAsync);
        api.MapPost(RouteConstants.Workspaces, CreateWorkspaceEndpoint.HandleAsync);
    }

    private static void MapWorkspaceEndpoints(IEndpointRouteBuilder api)
    {
        var workspace = api.MapGroup(string.Empty);
        workspace.AddEndpointFilter(new WorkspaceNameFilter());
        workspace.MapGet(RouteConstants.Workspace, GetWorkspaceEndpoint.HandleAsync);
        workspace.MapPut(RouteConstants.Workspace, UpdateWorkspaceEndpoint.HandleAsync);
        workspace.MapGet(RouteConstants.Permissions, GetPermissionsEndpoint.HandleAsync);
        MapEntityEndpoints(workspace);
        MapRelationshipEndpoints(workspace);
    }

    private static void MapEntityEndpoints(IEndpointRouteBuilder workspace)
    {
        workspace.MapGet(RouteConstants.Entities, ListEntitiesEndpoint.HandleAsync);
        workspace.MapPost(RouteConstants.Entities, CreateEntityEndpoint.HandleAsync);
        workspace.MapGet(RouteConstants.Entity, GetEntityEndpoint.HandleAsync);
        workspace.MapPut(RouteConstants.Entity, UpdateEntityEndpoint.HandleAsync);
        workspace.MapDelete(RouteConstants.Entity, DeleteEntityEndpoint.HandleAsync);
        workspace.MapGet(RouteConstants.EntityBases, ListBasesEndpoint.HandleAsync);
        workspace.MapGet(RouteConstants.EntityTags, ListTagsEndpoint.HandleAsync);
    }

    private static void MapRelationshipEndpoints(IEndpointRouteBuilder workspace)
    {
        workspace.MapPost(RouteConstants.Relationships, AddRelationshipEndpoint.HandleAsync);
        workspace.MapPut(RouteConstants.Relationship, UpdateRelationshipEndpoint.HandleAsync);
        workspace.MapDelete(RouteConstants.Relationship, RemoveRelationshipEndpoint.HandleAsync);
    }
}