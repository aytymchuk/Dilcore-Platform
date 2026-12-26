using Dilcore.WebApp.Components.Common;
using Dilcore.WebApp.Models.Tenants;
using Dilcore.WebApp.Services;
using Dilcore.WebApp.Constants;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MediatR;
using FluentResults;

namespace Dilcore.WebApp.Features.Tenants.List;

public partial class TenantList : AsyncComponentBase
{
    [Inject] private ISender Mediator { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private IAppNavigator AppNavigator { get; set; } = default!;

    private List<Tenant>? _tenants;

    protected override async Task OnInitializedAsync()
    {
        await LoadTenantsAsync();
    }

    private async Task LoadTenantsAsync()
    {
        await ExecuteAsync(LoadTenantsCoreAsync, LoadingConstants.Tenants);
    }

    private async Task LoadTenantsCoreAsync()
    {
        var result = await Mediator.Send(new GetTenantListQuery());
        ApplyTenantListResult(result);
    }

    private void ApplyTenantListResult(Result<List<Tenant>> result)
    {
        if (result.IsSuccess)
        {
            _tenants = result.Value;
            return;
        }

        // Error handled in Behavior
        _tenants = new List<Tenant>();
    }

    private async Task OpenCreateDialogAsync()
    {
        var options = CreateDialogOptions();
        var dialog = await DialogService.ShowAsync<Features.Tenants.Create.CreateTenantDialog>("", options);
        var result = await dialog.Result;

        if (ShouldReloadAfterDialog(result))
        {
            await OnInitializedAsync();
        }
    }

    private static DialogOptions CreateDialogOptions()
    {
        return new DialogOptions
        {
            NoHeader = true,
            BackgroundClass = "backdrop-blur-sm",
            CloseOnEscapeKey = true,
            // Disable default backdrop click to handle it manually with animation
            BackdropClick = true
        };
    }

    private static bool ShouldReloadAfterDialog(DialogResult? result)
    {
        return result is not null && !result.Canceled && result.Data != null;
    }

    [CascadingParameter]
    public TenantState? CurrentTenantState { get; set; }

    private bool IsActive(Tenant tenant)
    {
        return CurrentTenantState?.SystemName == tenant.SystemName;
    }

    private void OnTenantSelected(Tenant tenant)
    {
        AppNavigator.ToTenantWorkspace(tenant.SystemName);
    }
}
