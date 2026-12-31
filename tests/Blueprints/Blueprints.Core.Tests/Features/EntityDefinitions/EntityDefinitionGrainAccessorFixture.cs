using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions;

internal sealed class EntityDefinitionGrainAccessorFixture
{
    public EntityDefinitionGrainAccessorFixture()
    {
        TenantId = Guid.CreateVersion7();
        GrainFactory = new Mock<IGrainFactory>();
        TenantContextResolver = new Mock<ITenantContextResolver>();
        SetupTenant(TenantId);
        SetupDefaultRelationships();
        Accessor = new EntityDefinitionGrainAccessor(GrainFactory.Object, TenantContextResolver.Object);
    }

    public Guid TenantId { get; }

    public Mock<IGrainFactory> GrainFactory { get; }

    public Mock<ITenantContextResolver> TenantContextResolver { get; }

    public EntityDefinitionGrainAccessor Accessor { get; }

    public void SetupGrain(Guid entityId, IEntityDefinitionGrain grain)
    {
        GrainFactory
            .Setup(factory => factory.GetGrain<IEntityDefinitionGrain>(entityId, TenantGrainKey.Format(TenantId), null))
            .Returns(grain);
    }

    public void SetupAnyGrain(IEntityDefinitionGrain grain)
    {
        GrainFactory
            .Setup(factory => factory.GetGrain<IEntityDefinitionGrain>(It.IsAny<Guid>(), TenantGrainKey.Format(TenantId), null))
            .Returns(grain);
    }

    public void SetupRelationships(IEntityRelationshipGrain grain)
    {
        GrainFactory
            .Setup(factory => factory.GetGrain<IEntityRelationshipGrain>(TenantGrainKey.Format(TenantId), null))
            .Returns(grain);
    }

    public void SetupModelLock(IEntityModelLockGrain modelLock)
    {
        GrainFactory
            .Setup(factory => factory.GetGrain<IEntityModelLockGrain>(TenantGrainKey.Format(TenantId), null))
            .Returns(modelLock);
    }

    public void VerifyNeverCalled()
    {
        GrainFactory.Verify(
            factory => factory.GetGrain<IEntityDefinitionGrain>(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    public void VerifyRelationshipsNeverCalled()
    {
        GrainFactory.Verify(
            factory => factory.GetGrain<IEntityRelationshipGrain>(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    private void SetupDefaultRelationships()
    {
        var relationships = new Mock<IEntityRelationshipGrain>();
        relationships.Setup(grain => grain.DrainPendingAsync()).Returns(Task.CompletedTask);
        SetupRelationships(relationships.Object);
    }

    private void SetupTenant(Guid tenantId)
    {
        var tenantContext = new TenantContext(tenantId, "tenant", "storage");
        TenantContextResolver
            .Setup(resolver => resolver.Resolve())
            .Returns(tenantContext);
    }
}