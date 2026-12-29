using Dilcore.Identity.Contracts.Profile;

namespace Dilcore.WebApp.Bff.Features.Identity.Register;

internal sealed record RegisteredResponse(Guid Id)
{
    public static RegisteredResponse From(UserDto user) => new(user.Id);
}