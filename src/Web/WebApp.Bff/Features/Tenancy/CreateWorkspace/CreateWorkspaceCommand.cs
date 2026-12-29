using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Tenancy.CreateWorkspace;

internal sealed record CreateWorkspaceCommand(CreateWorkspaceRequest Request) : ICommand<CreatedWorkspaceResponse>;