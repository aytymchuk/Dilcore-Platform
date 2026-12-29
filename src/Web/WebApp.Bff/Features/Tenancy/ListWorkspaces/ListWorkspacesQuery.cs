using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Tenancy.ListWorkspaces;

internal sealed record ListWorkspacesQuery : IQuery<IReadOnlyList<WorkspaceSummary>>;