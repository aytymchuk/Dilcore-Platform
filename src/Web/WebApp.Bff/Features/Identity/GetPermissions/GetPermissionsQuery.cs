using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Identity.GetPermissions;

internal sealed record GetPermissionsQuery : IQuery<PermissionsResponse>;