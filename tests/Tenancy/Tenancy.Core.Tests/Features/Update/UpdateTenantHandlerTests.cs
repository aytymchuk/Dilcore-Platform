using Dilcore.MultiTenant.Abstractions;
using Dilcore.Tenancy.Core.Features.Update;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dilcore.Tenancy.Core.Tests.Features.Update;

[TestFixture]
public class UpdateTenantHandlerTests
{
    private const string Workspace = "olive-oak";

    private Mock<ITenantGrain> _grain = null!;
    private Mock<ITenantContext> _tenantContext = null!;
    private UpdateTenantHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _grain = new Mock<ITenantGrain>();
        _tenantContext = new Mock<ITenantContext>();
        _tenantContext.Setup(x => x.Name).Returns(Workspace);

        var grains = new Mock<IGrainFactory>();
        grains.Setup(x => x.GetGrain<ITenantGrain>(Workspace, null)).Returns(_grain.Object);

        var mapper = new MapperConfiguration(AddTenantMaps, new NullLoggerFactory()).CreateMapper();
        _sut = new UpdateTenantHandler(_tenantContext.Object, grains.Object, mapper);
    }

    [Test]
    public async Task Handle_WhenUpdated_ReturnsTheTenant()
    {
        // Arrange
        var dto = new Actors.Abstractions.TenantDto(
            Guid.CreateVersion7(), "New name", Workspace, "Text", "storage", true, DateTime.UtcNow, "user", 8);
        SetupResult(new TenantUpdateResult { Status = TenantUpdateStatus.Updated, Tenant = dto });

        // Act
        var result = await HandleAsync();

        // Assert
        var tenant = result.ShouldBeSuccessWithValue();
        tenant.ETag.ShouldBe(8);
        _grain.Verify(x => x.UpdateAsync(new UpdateTenantGrainCommand
        {
            DisplayName = "New name",
            Description = "Text",
            ETag = 7
        }));
    }

    [Test]
    public async Task Handle_WhenOutdated_ReturnsConflict()
    {
        // Arrange
        SetupResult(new TenantUpdateResult { Status = TenantUpdateStatus.Outdated });

        // Act
        var result = await HandleAsync();

        // Assert
        result.Errors.ShouldContain(e => e is ConflictError);
    }

    [Test]
    public async Task Handle_WhenNotFound_ReturnsNotFound()
    {
        // Arrange
        SetupResult(new TenantUpdateResult { Status = TenantUpdateStatus.NotFound });

        // Act
        var result = await HandleAsync();

        // Assert
        result.Errors.ShouldContain(e => e is NotFoundError);
    }

    [Test]
    public async Task Handle_WithoutTenant_ReturnsValidationError()
    {
        // Arrange
        _tenantContext.Setup(x => x.Name).Returns((string?)null);

        // Act
        var result = await HandleAsync();

        // Assert
        result.Errors.ShouldContain(e => e is ValidationError);
    }

    private Task<FluentResults.Result<Tenant>> HandleAsync() =>
        _sut.Handle(new UpdateTenantCommand("New name", "Text", 7), CancellationToken.None);

    private void SetupResult(TenantUpdateResult result) =>
        _grain.Setup(x => x.UpdateAsync(It.IsAny<UpdateTenantGrainCommand>())).ReturnsAsync(result);

    private static void AddTenantMaps(IMapperConfigurationExpression configuration) =>
        configuration.AddMaps(typeof(TenantMappingProfile).Assembly);
}