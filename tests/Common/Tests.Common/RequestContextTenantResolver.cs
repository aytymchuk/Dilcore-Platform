using System.Diagnostics.CodeAnalysis;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.MultiTenant.Orleans.Extensions;

namespace Dilcore.Tests.Common;

/// <summary>Resolves the tenant a test put in the Orleans request context.</summary>
public sealed class RequestContextTenantResolver : ITenantContextResolver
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