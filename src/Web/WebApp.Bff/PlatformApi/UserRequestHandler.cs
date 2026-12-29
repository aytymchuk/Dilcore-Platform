using System.Net.Http.Headers;
using Dilcore.WebApp.Bff.Constants;
using Microsoft.AspNetCore.Authentication;

namespace Dilcore.WebApp.Bff.PlatformApi;

/// <summary>
/// Adds the session's access token, and the workspace of the address as `x-tenant`. Nothing else of the
/// browser's request reaches the API.
/// </summary>
internal sealed class UserRequestHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (accessor.HttpContext is { } context)
        {
            await AddTokenAsync(context, request);
            AddTenant(context, request);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private static async Task AddTokenAsync(HttpContext context, HttpRequestMessage request)
    {
        var token = await context.GetTokenAsync(AuthenticationConstants.AccessToken);
        request.Headers.Authorization = new AuthenticationHeaderValue(PlatformApiConstants.BearerScheme, token);
    }

    private static void AddTenant(HttpContext context, HttpRequestMessage request)
    {
        if (context.GetRouteValue(RouteConstants.WorkspaceParameter) is string workspace)
        {
            request.Headers.Add(PlatformApiConstants.TenantHeader, workspace);
        }
    }
}