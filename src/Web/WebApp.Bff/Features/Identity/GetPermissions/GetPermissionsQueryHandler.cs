using Dilcore.Identity.Contracts.Permissions;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Identity.GetPermissions;

internal sealed class GetPermissionsQueryHandler(IIdentityClient client, ApiAnswers answers)
    : IQueryHandler<GetPermissionsQuery, PermissionsResponse>
{
    public async Task<Result<PermissionsResponse>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetCurrentUserPermissionsAsync(cancellationToken);

        return answers.Read<UserPermissionsDto, PermissionsResponse>(answer, PermissionsResponse.From);
    }
}