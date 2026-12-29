using Dilcore.Identity.Contracts.Profile;

namespace Dilcore.WebApp.Bff.Features.Identity.GetProfile;

internal sealed record ProfileResponse(Guid Id, string Email, string FirstName, string LastName)
{
    public static ProfileResponse From(UserDto user) => new(user.Id, user.Email, user.FirstName, user.LastName);
}