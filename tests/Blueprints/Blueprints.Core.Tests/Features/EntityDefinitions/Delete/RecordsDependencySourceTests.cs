using Dilcore.Blueprints.Core;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;
using Dilcore.Data.Actors.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Delete;

[TestFixture]
public class RecordsDependencySourceTests
{
    private readonly Guid _tenantA = Guid.CreateVersion7();
    private readonly Guid _tenantB = Guid.CreateVersion7();
    private readonly EntityDefinition _customer = new()
    {
        Id = Guid.CreateVersion7(),
        SchemaName = "customer",
        DisplayName = "Customer"
    };

    private Mock<IGrainFactory> _grainFactory = null!;
    private Mock<IEntityRecordsGrain> _tenantARecords = null!;
    private Mock<IEntityRecordsGrain> _tenantBRecords = null!;

    [SetUp]
    public void Setup()
    {
        _grainFactory = new Mock<IGrainFactory>();
        _tenantARecords = new Mock<IEntityRecordsGrain>();
        _tenantBRecords = new Mock<IEntityRecordsGrain>();
        SetupTenantGrain(_tenantA, _tenantARecords);
        SetupTenantGrain(_tenantB, _tenantBRecords);
    }

    [Test]
    public async Task FindAsync_WhenEntityIsAbstract_ShouldReturnEmptyWithoutCallingGrain()
    {
        // Arrange
        var abstractEntity = _customer with { IsAbstract = true };
        var sut = CreateSource(_tenantA);

        // Act
        var result = await sut.FindAsync(abstractEntity, CancellationToken.None);

        // Assert
        result.Value.ShouldBeEmpty();
        _grainFactory.Verify(x => x.GetGrain<IEntityRecordsGrain>(It.IsAny<string>(), null), Times.Never);
    }

    [Test]
    public async Task FindAsync_WhenConcreteEntityHasRecords_ShouldReturnRecordsBlocker()
    {
        // Arrange
        _tenantARecords.Setup(x => x.HasRecordsAsync("customer")).ReturnsAsync(true);
        var sut = CreateSource(_tenantA);

        // Act
        var result = await sut.FindAsync(_customer, CancellationToken.None);

        // Assert
        var blocker = result.Value.ShouldHaveSingleItem();
        blocker.Id.ShouldBe(_customer.Id);
        blocker.Name.ShouldBe("Customer");
        blocker.Kind.ShouldBe(DependencyKinds.Records);
        DependencyKinds.Records.ShouldBe("records");
    }

    [Test]
    public async Task FindAsync_WhenRecordsAreRemoved_ShouldReturnEmpty()
    {
        // Arrange
        _tenantARecords.Setup(x => x.HasRecordsAsync("customer")).ReturnsAsync(false);
        var sut = CreateSource(_tenantA);

        // Act
        var result = await sut.FindAsync(_customer, CancellationToken.None);

        // Assert
        result.Value.ShouldBeEmpty();
    }

    [Test]
    public async Task FindAsync_WhenRecordsExistOnlyInAnotherWorkspace_ShouldReturnEmpty()
    {
        // Arrange
        _tenantARecords.Setup(x => x.HasRecordsAsync("customer")).ReturnsAsync(false);
        _tenantBRecords.Setup(x => x.HasRecordsAsync("customer")).ReturnsAsync(true);
        var sut = CreateSource(_tenantA);

        // Act
        var result = await sut.FindAsync(_customer, CancellationToken.None);

        // Assert
        result.Value.ShouldBeEmpty();
        _tenantBRecords.Verify(x => x.HasRecordsAsync(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void AddBlueprintsApplication_ShouldRegisterRecordsDependencySourceAfterExistingSources()
    {
        // Arrange
        var services = CreateCoreServices();

        // Act
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var sources = scope.ServiceProvider.GetServices<IEntityDependencySource>().ToList();

        // Assert
        sources.Select(TypeOf).ShouldBe([
            typeof(BasedOnDependencySource),
            typeof(RelationshipDependencySource),
            typeof(RecordsDependencySource)
        ]);
    }

    private RecordsDependencySource CreateSource(Guid tenantId)
    {
        var tenantContext = new TenantContext(tenantId, "workspace", "ws_store");
        return new RecordsDependencySource(_grainFactory.Object, tenantContext);
    }

    private void SetupTenantGrain(Guid tenantId, Mock<IEntityRecordsGrain> grain) =>
        _grainFactory
            .Setup(x => x.GetGrain<IEntityRecordsGrain>(TenantGrainKey.Format(tenantId), null))
            .Returns(grain.Object);

    private ServiceCollection CreateCoreServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_grainFactory.Object);
        services.AddSingleton(Mock.Of<ITenantContextResolver>());
        services.AddScoped<ITenantContext>(CreateTenantContext);
        services.AddScoped(CreateRepository);
        services.AddBlueprintsApplication();
        return services;
    }

    private ITenantContext CreateTenantContext(IServiceProvider _) =>
        new TenantContext(_tenantA, "workspace", "ws_store");

    private static IEntityDefinitionRepository CreateRepository(IServiceProvider _) =>
        Mock.Of<IEntityDefinitionRepository>();

    private static Type TypeOf(IEntityDependencySource source) => source.GetType();
}