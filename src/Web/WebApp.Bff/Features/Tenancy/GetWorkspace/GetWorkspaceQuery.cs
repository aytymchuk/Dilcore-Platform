using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Tenancy.GetWorkspace;

internal sealed record GetWorkspaceQuery : IQuery<WorkspaceResponse>;