using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;

namespace Dilcore.MultiTenant.Orleans.Extensions.Tests;

[TestFixture]
public class OutgoingFilterTests
{
    private bool _invokeCalled;
    private ITenantContext? _resolvedContext;

    [SetUp]
    public void SetUp()
    {
        RequestContext.Clear();
        _invokeCalled = false;
        _resolvedContext = null;
    }

    [Test]
    public async Task Invoke_ShouldPropagateTenantContext_WhenResolverHasContext()
    {
        // Arrange
        var resolver = new Mock<ITenantContextResolver>();
        var logger = new Mock<ILogger<TenantOutgoingGrainCallFilter>>();
        var filter = new TenantOutgoingGrainCallFilter(resolver.Object, logger.Object);
        var context = CreateContext();
        _resolvedContext = new TenantContext(Guid.CreateVersion7(), "test-tenant", "storage-123");
        resolver.Setup(r => r.TryResolve(out It.Ref<ITenantContext?>.IsAny))
            .Callback(new TryResolveDelegate(AssignResolvedContext))
            .Returns(true);
        context.Setup(c => c.Invoke()).Returns(AssertPropagatedContextAsync);

        // Act
        await filter.Invoke(context.Object);

        // Assert
        _invokeCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Invoke_ShouldContinueChain_WhenNoTenantContext()
    {
        // Arrange
        var resolver = new Mock<ITenantContextResolver>();
        var logger = new Mock<ILogger<TenantOutgoingGrainCallFilter>>();
        var filter = new TenantOutgoingGrainCallFilter(resolver.Object, logger.Object);
        var context = CreateContext();
        SetupMissingTenantContext(resolver);
        context.Setup(c => c.Invoke()).Returns(MarkInvokedAsync);

        // Act
        await filter.Invoke(context.Object);

        // Assert
        _invokeCalled.ShouldBeTrue();
    }

    private void AssignResolvedContext(out ITenantContext? tenantContext)
    {
        tenantContext = _resolvedContext;
    }

    private static void SetupMissingTenantContext(Mock<ITenantContextResolver> resolver)
    {
        ITenantContext? tenantContext = null;
        resolver.Setup(r => r.TryResolve(out tenantContext)).Returns(false);
    }

    private Task MarkInvokedAsync()
    {
        _invokeCalled = true;
        return Task.CompletedTask;
    }

    private static Mock<IOutgoingGrainCallContext> CreateContext()
    {
        var context = new Mock<IOutgoingGrainCallContext>();
        var grainMock = new Mock<IGrain>();
        context.SetupGet(c => c.Grain).Returns(grainMock.Object);
        context.SetupGet(c => c.InterfaceMethod).Returns(typeof(ITestGrain).GetMethods().First());
        return context;
    }

    private Task AssertPropagatedContextAsync()
    {
        _invokeCalled = true;
        var propagatedContext = OrleansTenantContextAccessor.GetTenantContext();
        propagatedContext.ShouldNotBeNull();
        propagatedContext.Name.ShouldBe("test-tenant");
        propagatedContext.StorageIdentifier.ShouldBe("storage-123");
        return Task.CompletedTask;
    }
}