using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Shouldly;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions;

public class EntityDefinitionGrainAccessorTests
{
    [Test]
    public void Get_ShouldUseCurrentTenant_WhenTenantIsResolved()
    {
        // Arrange
        var fixture = new EntityDefinitionGrainAccessorFixture();
        var entityId = Guid.CreateVersion7();
        var grain = new Mock<IEntityDefinitionGrain>();

        fixture.SetupGrain(entityId, grain.Object);

        // Act
        var resolved = fixture.Accessor.Get(entityId);

        // Assert
        resolved.ShouldBe(grain.Object);
        fixture.GrainFactory.Verify(
            factory => factory.GetGrain<IEntityDefinitionGrain>(entityId, TenantGrainKey.Format(fixture.TenantId), null),
            Times.Once);
    }

    [Test]
    public void Get_ShouldThrow_WhenTenantCannotBeResolved()
    {
        // Arrange
        var (accessor, grainFactory) = CreateUnresolvedAccessor();

        // Act & Assert
        Should.Throw<TenantNotResolvedException>(GetWithoutTenant);
        grainFactory.Verify(
            factory => factory.GetGrain<IEntityDefinitionGrain>(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);

        void GetWithoutTenant()
        {
            accessor.Get(Guid.CreateVersion7());
        }
    }

    private static (EntityDefinitionGrainAccessor Accessor, Mock<IGrainFactory> GrainFactory) CreateUnresolvedAccessor()
    {
        var grainFactory = new Mock<IGrainFactory>();
        var resolver = new Mock<ITenantContextResolver>();
        resolver.Setup(x => x.Resolve()).Throws(new TenantNotResolvedException());
        return (new EntityDefinitionGrainAccessor(grainFactory.Object, resolver.Object), grainFactory);
    }
}