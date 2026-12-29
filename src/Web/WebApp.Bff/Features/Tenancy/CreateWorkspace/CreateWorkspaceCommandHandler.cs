using Dilcore.MediatR.Abstractions;
using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Tenancy.CreateWorkspace;

internal sealed class CreateWorkspaceCommandHandler(ITenancyClient client, ApiAnswers answers)
    : ICommandHandler<CreateWorkspaceCommand, CreatedWorkspaceResponse>
{
    public async Task<Result<CreatedWorkspaceResponse>> Handle(
        CreateWorkspaceCommand command,
        CancellationToken cancellationToken)
    {
        var typed = command.Request;
        var dto = new CreateTenantDto { Name = typed.Name ?? string.Empty, Description = typed.Description };

        var answer = await client.SafeCreateTenantAsync(dto, cancellationToken);

        return answers.Read<TenantDto, CreatedWorkspaceResponse>(answer, CreatedWorkspaceResponse.From);
    }
}