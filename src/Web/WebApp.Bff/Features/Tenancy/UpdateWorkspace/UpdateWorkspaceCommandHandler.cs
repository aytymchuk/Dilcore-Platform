using Dilcore.MediatR.Abstractions;
using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.Tenancy.Contracts.Tenants.Update;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using Dilcore.WebApp.Bff.Features.Tenancy.GetWorkspace;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Tenancy.UpdateWorkspace;

internal sealed class UpdateWorkspaceCommandHandler(ITenancyClient client, ApiAnswers answers)
    : ICommandHandler<UpdateWorkspaceCommand, WorkspaceResponse>
{
    public async Task<Result<WorkspaceResponse>> Handle(
        UpdateWorkspaceCommand command,
        CancellationToken cancellationToken)
    {
        var typed = command.Request;
        var name = typed.Name ?? string.Empty;
        var dto = new UpdateTenantDto { Name = name, Description = typed.Description, ETag = typed.ETag };

        var answer = await client.SafeUpdateTenantAsync(dto, cancellationToken);

        return answers.Read<TenantDto, WorkspaceResponse>(answer, WorkspaceResponse.From);
    }
}