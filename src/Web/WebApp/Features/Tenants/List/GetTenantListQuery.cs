using Dilcore.WebApp.Models.Tenants;
using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Features.Tenants.List;

/// <summary>
/// Query to retrieve the list of tenants.
/// </summary>
public record GetTenantListQuery : IQuery<List<Tenant>>;
