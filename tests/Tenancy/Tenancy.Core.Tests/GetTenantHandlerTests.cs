using Dilcore.MultiTenant.Abstractions;
using Dilcore.Tenancy.Core.Features.Get;
using Microsoft.Extensions.Logging;

namespace Dilcore.Tenancy.Core.Tests;

/// <summary>
/// Unit tests for GetTenantHandler using mocked dependencies.
/// </summary>
[TestFixture]
public class GetTenantHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<ITenantContext> _tenantContextMock = null!;
    private IMapper _mapper = null!;
    private GetTenantHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _tenantContextMock = new Mock<ITenantContext>();

        var loggerFactory = LoggerFactory.Create(AddConsoleLogging);

        var config = new MapperConfiguration(AddTenantMaps, loggerFactory);
        _mapper = config.CreateMapper();

        _sut = new GetTenantHandler(_tenantContextMock.Object, _grainFactoryMock.Object, _mapper);
    }

    [Test]
    public async Task Handle_ShouldReturnTenant_WhenFound()
    {
        // Arrange
        SetupTenant("test-tenant", new TenantDto(
            Guid.CreateVersion7(), "Test Tenant", "test-tenant", "A test tenant", "storage-identifier", true, DateTime.UtcNow, null));

        // Act
        var result = await _sut.Handle(new GetTenantQuery(), CancellationToken.None);

        // Assert
        var tenant = result.ShouldBeSuccessWithValue();
        tenant.Name.ShouldBe("Test Tenant");
        tenant.SystemName.ShouldBe("test-tenant");
    }

    [Test]
    public async Task Handle_ShouldReturnFail_WhenTenantNotFound()
    {
        // Arrange
        SetupTenant("nonexistent", null);

        // Act
        var result = await _sut.Handle(new GetTenantQuery(), CancellationToken.None);

        // Assert
        result.ShouldBeFailed();
        result.Errors.ShouldContain(e => e is NotFoundError);
    }

    private void SetupTenant(string tenantName, TenantDto? tenant)
    {
        _tenantContextMock.Setup(x => x.Name).Returns(tenantName);
        var tenantGrainMock = new Mock<ITenantGrain>();
        tenantGrainMock.Setup(x => x.GetAsync()).ReturnsAsync(tenant);
        _grainFactoryMock.Setup(x => x.GetGrain<ITenantGrain>(tenantName, null)).Returns(tenantGrainMock.Object);
    }

    private static void AddConsoleLogging(ILoggingBuilder builder)
    {
        builder.AddConsole();
    }

    private static void AddTenantMaps(IMapperConfigurationExpression configuration)
    {
        configuration.AddMaps(typeof(TenantMappingProfile).Assembly);
    }

    [Test]
    public async Task Handle_ShouldReturnFail_WhenTenantContextNameIsNull()
    {
        // Arrange
        _tenantContextMock.Setup(x => x.Name).Returns((string?)null);

        var query = new GetTenantQuery();

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldBeFailedWithMessage("Tenant name is required");
    }

    [Test]
    public async Task Handle_ShouldUseTenantContextName_ToGetGrain()
    {
        // Arrange
        const string tenantName = "specific-tenant";

        _tenantContextMock.Setup(x => x.Name).Returns(tenantName);

        var tenantGrainMock = new Mock<ITenantGrain>();
        tenantGrainMock.Setup(x => x.GetAsync()).ReturnsAsync((TenantDto?)null);

        _grainFactoryMock.Setup(x => x.GetGrain<ITenantGrain>(tenantName, null)).Returns(tenantGrainMock.Object);

        var query = new GetTenantQuery();

        // Act
        await _sut.Handle(query, CancellationToken.None);

        // Assert
        _grainFactoryMock.Verify(x => x.GetGrain<ITenantGrain>(tenantName, null), Times.Once);
    }
}