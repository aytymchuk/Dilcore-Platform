using Dilcore.MongoDB.Abstractions.Namespace;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.MongoDb;
using Shouldly;
using Moq;

namespace Dilcore.MultiTenant.MongoDb.Tests;

[TestFixture]
public class TenantDatabasePrefixResolverTests
{
    [Test]
    public async Task ResolveAsync_WhenTenantIsResolved_ReturnsStorageIdentifier()
    {
        // Arrange
        var sut = CreateResolver("tenant-a");

        // Act
        var result = await sut.ResolveAsync(new NamespaceResolutionRequest
        {
            LogicalName = "Blueprints",
            Target = NamespaceTarget.Database
        });

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("tenant-a");
    }

    [Test]
    public async Task ResolveAsync_WhenTenantIsMissing_ReturnsFailure()
    {
        // Arrange
        ITenantContext? resolved = null;
        var tenantContextResolver = new Mock<ITenantContextResolver>();
        tenantContextResolver.Setup(x => x.TryResolve(out resolved)).Returns(false);

        var sut = new TenantDatabasePrefixResolver(tenantContextResolver.Object);

        // Act
        var result = await sut.ResolveAsync(new NamespaceResolutionRequest
        {
            LogicalName = "Blueprints",
            Target = NamespaceTarget.Database
        });

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task ResolveAsync_WhenStorageIdentifierIsEmpty_ReturnsFailure()
    {
        // Arrange
        var sut = CreateResolver(" ");

        // Act
        var result = await sut.ResolveAsync(new NamespaceResolutionRequest
        {
            LogicalName = "Blueprints",
            Target = NamespaceTarget.Database
        });

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    private static TenantDatabasePrefixResolver CreateResolver(string storageIdentifier)
    {
        var tenant = new Mock<ITenantContext>();
        tenant.Setup(x => x.StorageIdentifier).Returns(storageIdentifier);
        ITenantContext? resolved = tenant.Object;
        var tenantContextResolver = new Mock<ITenantContextResolver>();
        tenantContextResolver.Setup(x => x.TryResolve(out resolved)).Returns(true);
        return new TenantDatabasePrefixResolver(tenantContextResolver.Object);
    }
}