using Dilcore.WebApp.Components.Common;
using Dilcore.WebApp.Models.Users;
using Dilcore.WebApp.Constants;
using Dilcore.WebApp.Features.Users.CurrentUser;
using FluentResults;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace Dilcore.WebApp.Features.Users;

/// <summary>
/// Cascading state provider for current user information.
/// Loads the user on initialization and provides loading/error state.
/// </summary>
public partial class UserStateProvider : AsyncComponentBase
{
    [Inject]
    private ISender Sender { get; set; } = null!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    [Inject]
    private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Gets the current user, or null if not loaded or not found.
    /// </summary>
    public UserModel? CurrentUser { get; internal set; }

    /// <summary>
    /// Gets whether the user was not found (needs registration).
    /// </summary>
    public bool IsUserNotFound { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();

        // Only load user if authenticated
        if (authState.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        await LoadCurrentUserAsync();
    }

    private async Task LoadCurrentUserAsync()
    {
        await ExecuteAsync(LoadCurrentUserCoreAsync, LoadingConstants.UserProfile);
    }

    private async Task LoadCurrentUserCoreAsync()
    {
        var result = await Sender.Send(new GetCurrentUserQuery());

        if (TrySetCurrentUser(result))
        {
            return;
        }

        RedirectIfUserMissing(result);
        // Other errors are handled by SnackbarResultBehavior
    }

    private bool TrySetCurrentUser(Result<UserModel?> result)
    {
        if (!result.IsSuccess || result.Value is null)
        {
            return false;
        }

        CurrentUser = result.Value;
        IsUserNotFound = false;
        return true;
    }

    private void RedirectIfUserMissing(Result<UserModel?> result)
    {
        if (!IsUserMissing(result))
        {
            return;
        }

        IsUserNotFound = true;
        CurrentUser = null;

        // Navigate to registration page and return to suppress the error from snackbar behavior
        NavigationManager.NavigateTo(UserRouteConstants.Register, forceLoad: false);
    }

    private static bool IsUserMissing(Result<UserModel?> result)
    {
        var missingValue = result.IsSuccess && result.Value is null;
        var notFoundError = result.Errors.OfType<UserNotFoundError>().Any();
        return missingValue || notFoundError;
    }
}
