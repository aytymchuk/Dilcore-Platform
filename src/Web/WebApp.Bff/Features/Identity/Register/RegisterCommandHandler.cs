using System.Security.Claims;
using Dilcore.Identity.Contracts.Profile;
using Dilcore.Identity.Contracts.Register;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Identity.Register;

internal sealed class RegisterCommandHandler(IIdentityClient client, ApiAnswers answers, IHttpContextAccessor accessor)
    : ICommandHandler<RegisterCommand, RegisteredResponse>
{
    public async Task<Result<RegisteredResponse>> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var typed = command.Request;
        var dto = new RegisterUserDto(Email(typed), typed.FirstName ?? string.Empty, typed.LastName ?? string.Empty);

        var answer = await client.SafeRegisterUserAsync(dto, cancellationToken);

        return answers.Read<UserDto, RegisteredResponse>(answer, RegisteredResponse.From);
    }

    // The session's address is verified, so the typed one counts only without it.
    private string Email(RegisterRequest typed)
    {
        var claim = accessor.HttpContext?.User.FindFirstValue(AuthenticationConstants.EmailClaim);
        if (string.IsNullOrWhiteSpace(claim))
        {
            return typed.Email ?? string.Empty;
        }

        return claim;
    }
}