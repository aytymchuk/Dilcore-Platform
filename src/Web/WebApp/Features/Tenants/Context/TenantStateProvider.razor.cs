using Dilcore.WebApp.Components.Common;
using Dilcore.WebApp.Features.Tenants.Get;
using Dilcore.WebApp.Models.Tenants;
using Dilcore.WebApp.Services;
using Dilcore.WebApp.Constants;
using FluentResults;
using MediatR;
using Microsoft.AspNetCore.Components;

namespace Dilcore.WebApp.Features.Tenants.Context;

/// <summary>
/// Cascading state provider for tenant context that resolves tenant from URL and provides it to child components.
/// </summary>
public partial class TenantStateProvider : AsyncComponentBase, IDisposable
{
    [Inject]
    private ISender Sender { get; set; } = null!;

    [Inject]
    private IBlazorTenantAccessor TenantAccessor { get; set; } = null!;

    [Parameter, EditorRequired]
    public string SystemName { get; set; } = string.Empty;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    public TenantState? CurrentTenantState { get; private set; }

    public string? ErrorMessage { get; private set; }

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrEmpty(SystemName))
        {
            return;
        }

        await LoadTenantAsync();
    }

    private CancellationTokenSource? _reloadCts;

    private async Task LoadTenantAsync()
    {
        var token = RestartReloadToken();

        try
        {
            await ExecuteAsync(LoadTenant, LoadingConstants.WorkspaceData);

            Task LoadTenant() => LoadTenantCoreAsync(token);
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation
        }
    }

    private CancellationToken RestartReloadToken()
    {
        // Cancel previous load if any
        _reloadCts?.Cancel();
        _reloadCts?.Dispose();
        _reloadCts = new CancellationTokenSource();
        return _reloadCts.Token;
    }

    private async Task LoadTenantCoreAsync(CancellationToken token)
    {
        // Redundant check removed as OnParametersSetAsync handles it
        TenantAccessor.TenantName = SystemName;

        var result = await Sender.Send(new GetCurrentTenantQuery(), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        ApplyTenantResult(result);
    }

    private void ApplyTenantResult(Result<Tenant> result)
    {
        if (result.IsFailed)
        {
            ApplyFailedTenant(result);
            return;
        }

        if (result.ValueOrDefault is null)
        {
            ApplyMissingTenant();
            return;
        }

        ApplyLoadedTenant(result.Value);
    }

    private void ApplyFailedTenant(Result<Tenant> result)
    {
        CurrentTenantState = null;
        ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Unspecified error occurred.";
    }

    private void ApplyMissingTenant()
    {
        CurrentTenantState = null;
        ErrorMessage = "Tenant not found.";
    }

    private void ApplyLoadedTenant(Tenant tenant)
    {
        if (!tenant.SystemName.Equals(SystemName, StringComparison.OrdinalIgnoreCase))
        {
            ApplyMismatchedTenant();
            return;
        }

        CurrentTenantState = new TenantState(tenant.SystemName, tenant.Name);
        ErrorMessage = null;
    }

    private void ApplyMismatchedTenant()
    {
        ErrorMessage = $"Tenant '{SystemName}' not found or you don't have access to it.";
        CurrentTenantState = null;
    }

    public void Dispose()
    {
        _reloadCts?.Cancel();
        _reloadCts?.Dispose();
    }
}
