using Dilcore.MultiTenant.Abstractions;
using Moq;
using Shouldly;

namespace Dilcore.MultiTenant.Abstractions.Tests;

[TestFixture]
public class GrainTenantExtensionsTests
{
    private readonly Guid _tenantId = Guid.CreateVersion7();

    [Test]
    public void EnsureCurrentTenant_SameTenant_Passes()
    {
        // Arrange
        var resolver = ResolverFor(new TenantContext(_tenantId, "tenant", "store"));

        // Act & Assert
        Should.NotThrow(Check);

        void Check() => resolver.EnsureCurrentTenant(_tenantId);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void EnsureCurrentTenant_OtherOrMissingTenant_Throws(bool hasContext)
    {
        // Arrange
        var context = hasContext ? new TenantContext(Guid.CreateVersion7(), "other", "store") : null;
        var resolver = ResolverFor(context);

        // Act & Assert
        Should.Throw<InvalidOperationException>(Check);

        void Check() => resolver.EnsureCurrentTenant(_tenantId);
    }

    private static ITenantContextResolver ResolverFor(ITenantContext? context)
    {
        var resolver = new Mock<ITenantContextResolver>();
        resolver.Setup(x => x.TryResolve(out context)).Returns(context is { });
        return resolver.Object;
    }
}