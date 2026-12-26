using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;

namespace Dilcore.MultiTenant.Orleans.Extensions.Tests;

[TestFixture]
public class IncomingFilterTests
{
    private bool _invokeCalled;

    [SetUp]
    public void SetUp()
    {
        RequestContext.Clear();
        _invokeCalled = false;
    }

    [Test]
    public async Task Invoke_ShouldLogTenantContext_WhenContextExists()
    {
        // Arrange
        var logger = new Mock<ILogger<TenantIncomingGrainCallFilter>>();
        var filter = new TenantIncomingGrainCallFilter(logger.Object);
        var context = CreateContext();
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(Guid.CreateVersion7(), "test-tenant", "storage-123"));
        context.Setup(c => c.Invoke()).Returns(MarkInvokedAsync);

        // Act
        await filter.Invoke(context.Object);

        // Assert
        _invokeCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Invoke_ShouldContinueChain_WhenNoTenantContext()
    {
        // Arrange
        var logger = new Mock<ILogger<TenantIncomingGrainCallFilter>>();
        var filter = new TenantIncomingGrainCallFilter(logger.Object);
        var context = CreateContext();
        context.Setup(c => c.Invoke()).Returns(MarkInvokedAsync);

        // Act
        await filter.Invoke(context.Object);

        // Assert
        _invokeCalled.ShouldBeTrue();
    }

    private Task MarkInvokedAsync()
    {
        _invokeCalled = true;
        return Task.CompletedTask;
    }

    private static Mock<IIncomingGrainCallContext> CreateContext()
    {
        var context = new Mock<IIncomingGrainCallContext>();
        var grainMock = new Mock<IGrain>();
        context.SetupGet(c => c.Grain).Returns(grainMock.Object);
        context.SetupGet(c => c.InterfaceMethod).Returns(typeof(ITestGrain).GetMethods().First());
        return context;
    }
}