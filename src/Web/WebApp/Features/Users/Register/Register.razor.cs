using System.Security.Claims;
using Dilcore.WebApp.Components.Common;
using Dilcore.WebApp.Features.Users.CurrentUser;
using Dilcore.WebApp.Models.Users;
using Dilcore.WebApp.Validation;
using FluentResults;
using MediatR;
using Microsoft.AspNetCore.Components;

namespace Dilcore.WebApp.Features.Users.Register;

/// <summary>
/// Code-behind for the Register page.
/// </summary>
public partial class Register : AsyncComponentBase
{
    [Inject]
    private ISender Sender { get; set; } = null!;

    [Inject]
    private Services.IAppNavigator AppNavigator { get; set; } = null!;

    [Inject]
    private MudBlazor.ISnackbar Snackbar { get; set; } = null!;

    [Inject]
    private Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;

    private MudBlazor.MudForm _form = null!;
    private readonly RegisterUserParameters _model = new();
    private readonly FluentValidationAdapter<RegisterUserParameters> _validationAdapter = new(new RegisterUserParametersValidator());
    private bool _isFormValid;

    /// <summary>
    /// FluentValidation wrapper for MudBlazor form validation.
    /// </summary>
    private Func<object, string, Task<IEnumerable<string>>> ValidateValue => _validationAdapter.ValidateValueAsync;

    protected override async Task OnInitializedAsync()
    {
        await ExecuteBusyAsync(InitializeRegistrationAsync);
    }

    /// <summary>
    /// If the current user already exists in the system, redirects to home and returns true; otherwise returns false.
    /// </summary>
    private async Task InitializeRegistrationAsync()
    {
        if (await CheckExistingUserAndRedirectAsync())
        {
            return;
        }

        await PopulateModelFromClaimsAsync();
        _isFormValid = await _validationAdapter.ValidateAsync(_model);
    }

    private async Task<bool> CheckExistingUserAndRedirectAsync()
    {
        var result = await Sender.Send(new GetCurrentUserQuery());
        if (result.IsSuccess && result.ValueOrDefault is not null)
        {
            AppNavigator.ToHome(forceLoad: true);
            return true;
        }

        return false;
    }

    private async Task PopulateModelFromClaimsAsync()
    {
        var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            return;
        }

        ApplyClaimsToModel(user);
    }

    private void ApplyClaimsToModel(ClaimsPrincipal user)
    {
        _model.Email = FindClaim(user, ClaimTypes.Email, "email");
        _model.FirstName = FindClaim(user, ClaimTypes.GivenName, "given_name");
        _model.LastName = FindClaim(user, ClaimTypes.Surname, "family_name");
    }

    private static string FindClaim(ClaimsPrincipal user, string primaryType, string fallbackType)
    {
        return user.FindFirst(primaryType)?.Value
               ?? user.FindFirst(fallbackType)?.Value
               ?? string.Empty;
    }

    private async Task OnSubmitAsync()
    {
        await _form.Validate();

        if (!_form.IsValid)
        {
            return;
        }

        await ExecuteBusyAsync(RegisterCurrentUserAsync);
    }

    private async Task RegisterCurrentUserAsync()
    {
        var command = new RegisterCommand(_model);
        var result = await Sender.Send(command);
        CompleteRegistration(result);
        // Note: Errors are handled by SnackbarResultBehavior
    }

    private void CompleteRegistration(Result<UserModel> result)
    {
        if (!result.IsSuccess)
        {
            return;
        }

        Snackbar.Add("Registration successful! Welcome to the platform.", MudBlazor.Severity.Success);
        AppNavigator.ToHome(forceLoad: true);
    }
}
