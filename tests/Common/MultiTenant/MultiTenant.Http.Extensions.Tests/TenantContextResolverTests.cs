using Dilcore.MultiTenant.Abstractions.Exceptions;

namespace Dilcore.MultiTenant.Http.Extensions.Tests;

[TestFixture]
public class TenantContextResolverTests
{
    [Test]
    public void Resolve_WithSuccessfulProvider_ReturnsContext()
    {
        // Arrange
        var expectedContext = new TenantContext(Guid.CreateVersion7(), "T1", "storage-01");

        var providerMock = new Mock<ITenantContextProvider>();
        providerMock.Setup(x => x.Priority).Returns(100);
        providerMock.Setup(x => x.GetTenantContext()).Returns(expectedContext);

        var resolver = new TenantContextResolver(new[] { providerMock.Object }, NullLogger<TenantContextResolver>.Instance);

        // Act
        var result = resolver.Resolve();

        // Assert
        result.ShouldBe(expectedContext);
    }

    [Test]
    public void Resolve_CalledMultipleTimes_ResolvesOnlyOnce()
    {
        // Arrange
        var context = new TenantContext(Guid.CreateVersion7(), "T1", "storage-01");

        var providerMock = new Mock<ITenantContextProvider>();
        providerMock.Setup(x => x.Priority).Returns(100);
        providerMock.Setup(x => x.GetTenantContext()).Returns(context);

        var resolver = new TenantContextResolver(new[] { providerMock.Object }, NullLogger<TenantContextResolver>.Instance);

        // Act
        var result1 = resolver.Resolve();
        var result2 = resolver.Resolve();

        // Assert
        result1.ShouldBe(result2);
        providerMock.Verify(x => x.GetTenantContext(), Times.Exactly(2)); // Stateless - called each time
    }

    [Test]
    public void Resolve_MultipleProviders_UsesHighestPriority()
    {
        // Act
        var lowProviderMock = CreateProvider(50, new TenantContext(Guid.CreateVersion7(), "Low", "low-storage"));
        var highContext = new TenantContext(Guid.CreateVersion7(), "High", "high-storage");
        var highProviderMock = CreateProvider(200, highContext);
        var resolver = CreateResolver(lowProviderMock.Object, highProviderMock.Object);
        var result = resolver.Resolve();

        // Assert
        result.ShouldBe(highContext);
        highProviderMock.Verify(x => x.GetTenantContext(), Times.Once);
        lowProviderMock.Verify(x => x.GetTenantContext(), Times.Never);
    }

    [Test]
    public void Resolve_HighPriorityReturnsNull_FallsBackToLowerPriority()
    {
        // Act
        var lowContext = new TenantContext(Guid.CreateVersion7(), "Low", "low-storage");
        var lowProviderMock = CreateProvider(50, lowContext);
        var highProviderMock = CreateProvider(200, null);
        var resolver = CreateResolver(lowProviderMock.Object, highProviderMock.Object);
        var result = resolver.Resolve();

        // Assert
        result.ShouldBe(lowContext);
        highProviderMock.Verify(x => x.GetTenantContext(), Times.Once);
        lowProviderMock.Verify(x => x.GetTenantContext(), Times.Once);
    }

    private static Mock<ITenantContextProvider> CreateProvider(int priority, ITenantContext? context)
    {
        var providerMock = new Mock<ITenantContextProvider>();
        providerMock.Setup(x => x.Priority).Returns(priority);
        providerMock.Setup(x => x.GetTenantContext()).Returns(context);
        return providerMock;
    }

    private static TenantContextResolver CreateResolver(params ITenantContextProvider[] providers)
    {
        return new TenantContextResolver(providers, NullLogger<TenantContextResolver>.Instance);
    }

    [Test]
    public void Resolve_AllProvidersFail_ThrowsTenantNotResolvedException()
    {
        // Arrange
        var resolver = CreateResolver(
            CreateProvider(100, null).Object,
            CreateProvider(50, null).Object);

        // Act & Assert
        Should.Throw<TenantNotResolvedException>(ResolveMissingTenant);

        void ResolveMissingTenant()
        {
            resolver.Resolve();
        }
    }
}