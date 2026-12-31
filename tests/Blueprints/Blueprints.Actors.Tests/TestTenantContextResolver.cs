using System.Diagnostics.CodeAnalysis;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.MultiTenant.Orleans.Extensions;

namespace Dilcore.Blueprints.Actors.Tests;

internal sealed class TestTenantContextResolver : ITenantContextResolver
{
    public ITenantContext Resolve()
    {
        if (TryResolve(out var context))
        {
            return context;
        }

        throw new TenantNotResolvedException("Unable to resolve tenant context.");
    }

    public bool TryResolve([NotNullWhen(true)] out ITenantContext? tenantContext)
    {
        tenantContext = OrleansTenantContextAccessor.GetTenantContext();
        return tenantContext is not null;
    }
}