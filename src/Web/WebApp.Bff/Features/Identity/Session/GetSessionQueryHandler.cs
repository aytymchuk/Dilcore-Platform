using System.Security.Claims;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApp.Bff.Constants;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Identity.Session;

internal sealed class GetSessionQueryHandler(IHttpContextAccessor accessor)
    : IQueryHandler<GetSessionQuery, SessionResponse>
{
    private const string GivenNameClaim = "given_name";
    private const string FamilyNameClaim = "family_name";
    private const string NameClaim = "name";
    private const string NotSignedIn = "The user is not signed in.";

    public Task<Result<SessionResponse>> Handle(GetSessionQuery request, CancellationToken cancellationToken)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            return Task.FromResult(Result.Ok(ToSession(user)));
        }

        return Task.FromResult(Result.Fail<SessionResponse>(NotSignedIn));
    }

    private static SessionResponse ToSession(ClaimsPrincipal user)
    {
        var email = user.FindFirstValue(AuthenticationConstants.EmailClaim) ?? string.Empty;

        var firstName = user.FindFirstValue(GivenNameClaim) ?? string.Empty;
        var lastName = user.FindFirstValue(FamilyNameClaim) ?? string.Empty;

        return new SessionResponse(DisplayName(user, firstName, lastName, email), email, firstName, lastName);
    }

    // Clerk does not require a first or last name.
    private static string DisplayName(ClaimsPrincipal user, string firstName, string lastName, string email)
    {
        string[] parts = [firstName, lastName];
        var fullName = string.Join(' ', parts.Where(HasText));
        if (HasText(fullName))
        {
            return fullName;
        }

        return user.FindFirstValue(NameClaim) ?? email;
    }

    private static bool HasText(string value) => !string.IsNullOrWhiteSpace(value);
}