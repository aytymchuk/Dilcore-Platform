using Dilcore.MediatR.Abstractions;
using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Tenancy.ListWorkspaces;

internal sealed class ListWorkspacesQueryHandler(ITenancyClient client, ApiAnswers answers)
    : IQueryHandler<ListWorkspacesQuery, IReadOnlyList<WorkspaceSummary>>
{
    public async Task<Result<IReadOnlyList<WorkspaceSummary>>> Handle(ListWorkspacesQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetTenantsListAsync(cancellationToken);

        return answers.Read<IReadOnlyList<TenantDto>, IReadOnlyList<WorkspaceSummary>>(answer, WorkspaceSummary.FromList);
    }
}