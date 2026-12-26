using Dilcore.Tests.Common.Fixtures;

namespace Dilcore.MultiTenant.Orleans.Extensions.Tests;

/// <summary>
/// Configures the TestCluster for tenant context integration tests.
/// </summary>
public class ClusterFixture : CommonClusterFixture<TenantContextConfigurator>
{
}
