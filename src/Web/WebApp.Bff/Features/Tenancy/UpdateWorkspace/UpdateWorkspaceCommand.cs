using Dilcore.MediatR.Abstractions;
using Dilcore.WebApp.Bff.Features.Tenancy.GetWorkspace;

namespace Dilcore.WebApp.Bff.Features.Tenancy.UpdateWorkspace;

internal sealed record UpdateWorkspaceCommand(UpdateWorkspaceRequest Request) : ICommand<WorkspaceResponse>;