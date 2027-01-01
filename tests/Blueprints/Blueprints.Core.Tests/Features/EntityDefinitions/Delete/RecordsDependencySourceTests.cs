using Dilcore.Blueprints.Core;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;
using Dilcore.Data.Actors.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Delete;

[TestFixture]
public class RecordsDependencySourceTests
{
    private readonly EntityDefinition _customer = new()
    {
        Id = Guid.CreateVersion7(),
        SchemaName = "customer",
        DisplayName = "Customer"
    };

    private Mock<IGrainFactory> _grainFactory = null!;
    private Mock<IEntityRecordsGrain> _records = null!;

    [SetUp]
    public void Setup()
    {
        _grainFactory = new Mock<IGrainFactory>();
        _records = new Mock<IEntityRecordsGrain>();
        _grainFactory.Setup(x => x.GetGrain<IEntityRecordsGrain>(_customer.Id, null)).Returns(_records.Object);
    }

    [Test]
    public async Task FindAsync_WhenEntityBecameAbstractAfterRecordsWereStored_ShouldReturnRecordsBlocker()
    {
        // Arrange
        _records.Setup(x => x.HasRecordsAsync("customer")).ReturnsAsync(true);
        var sut = CreateSource();

        // Act
        var result = await sut.FindAsync(_customer with { IsAbstract = true }, CancellationToken.None);

        // Assert
        result.Value.ShouldHaveSingleItem().Kind.ShouldBe(DependencyKinds.Records);
    }

    [Test]
    public async Task FindAsync_WhenConcreteEntityHasRecords_ShouldReturnRecordsBlocker()
    {
        // Arrange
        _records.Setup(x => x.HasRecordsAsync("customer")).ReturnsAsync(true);
        var sut = CreateSource();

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
        _records.Setup(x => x.HasRecordsAsync("customer")).ReturnsAsync(false);
        var sut = CreateSource();

        // Act
        var result = await sut.FindAsync(_customer, CancellationToken.None);

        // Assert
        result.Value.ShouldBeEmpty();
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

    private RecordsDependencySource CreateSource() => new(_grainFactory.Object);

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
        new TenantContext(Guid.CreateVersion7(), "workspace", "ws_store");

    private static IEntityDefinitionRepository CreateRepository(IServiceProvider _) =>
        Mock.Of<IEntityDefinitionRepository>();

    private static Type TypeOf(IEntityDependencySource source) => source.GetType();
}