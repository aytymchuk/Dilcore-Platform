using Dilcore.MediatR.Abstractions;
using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Tenancy.GetWorkspace;

internal sealed class GetWorkspaceQueryHandler(ITenancyClient client, ApiAnswers answers)
    : IQueryHandler<GetWorkspaceQuery, WorkspaceResponse>
{
    public async Task<Result<WorkspaceResponse>> Handle(GetWorkspaceQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetTenantAsync(cancellationToken);

        return answers.Read<TenantDto, WorkspaceResponse>(answer, WorkspaceResponse.From);
    }
}