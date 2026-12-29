using Dilcore.Identity.Contracts.Profile;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Identity.GetProfile;

internal sealed class GetProfileQueryHandler(IIdentityClient client, ApiAnswers answers)
    : IQueryHandler<GetProfileQuery, ProfileResponse>
{
    public async Task<Result<ProfileResponse>> Handle(GetProfileQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetCurrentUserAsync(cancellationToken);

        return answers.Read<UserDto, ProfileResponse>(answer, ProfileResponse.From);
    }
}