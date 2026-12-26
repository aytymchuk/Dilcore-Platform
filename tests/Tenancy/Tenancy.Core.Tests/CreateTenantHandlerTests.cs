using Dilcore.Tenancy.Core.Features.Create;
using Microsoft.Extensions.Logging.Abstractions;
using ActorDto = Dilcore.Tenancy.Actors.Abstractions.TenantDto;

namespace Dilcore.Tenancy.Core.Tests;

/// <summary>
/// Unit tests for CreateTenantHandler using mocked grain factory.
/// </summary>
[TestFixture]
public class CreateTenantHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private IMapper _mapper = null!;
    private CreateTenantHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        var loggerFactory = new NullLoggerFactory();

        var config = new MapperConfiguration(AddTenantMaps, loggerFactory);
        _mapper = config.CreateMapper();

        _sut = new CreateTenantHandler(_grainFactoryMock.Object, _mapper);
    }

    [Test]
    public async Task Handle_ShouldCallGrain_WithKebabCaseName()
    {
        // Arrange
        const string displayName = "My Test Tenant";
        const string expectedKebabName = "my-test-tenant";
        var tenantGrainMock = SetupSuccessfulCreate(displayName, expectedKebabName, "A test tenant");

        // Act
        var result = await _sut.Handle(new CreateTenantCommand(displayName, "A test tenant"), CancellationToken.None);

        // Assert
        result.ShouldBeSuccessWithValue().SystemName.ShouldBe(expectedKebabName);
        tenantGrainMock.Verify(
            x => x.CreateAsync(It.Is<CreateTenantGrainCommand>(c => c.DisplayName == displayName && c.Description == "A test tenant")),
            Times.Once);
    }

    [Test]
    public async Task Handle_ShouldConvertName_ToKebabCase()
    {
        // Arrange
        SetupSuccessfulCreate("UPPERCASE With Spaces", "uppercase-with-spaces", "Test");

        // Act
        var result = await _sut.Handle(new CreateTenantCommand("UPPERCASE With Spaces", "Test"), CancellationToken.None);

        // Assert
        result.ShouldBeSuccess();
        _grainFactoryMock.Verify(x => x.GetGrain<ITenantGrain>("uppercase-with-spaces", null), Times.Once);
    }

    [Test]
    public async Task Handle_ShouldReturnTenantDto_FromGrain()
    {
        // Arrange
        var createdAt = DateTime.UtcNow;
        SetupSuccessfulCreate("Return Test", "return-test", "Description", createdAt);

        // Act
        var result = await _sut.Handle(new CreateTenantCommand("Return Test", "Description"), CancellationToken.None);

        // Assert
        var tenant = result.ShouldBeSuccessWithValue();
        tenant.CreatedAt.ShouldBe(createdAt);
        tenant.Name.ShouldBe("Return Test");
        tenant.Description.ShouldBe("Description");
    }

    [Test]
    public async Task Handle_ShouldFail_WhenTenantAlreadyExists()
    {
        // Arrange
        var tenantGrainMock = SetupExistingTenant("Existing Tenant", "existing-tenant");

        // Act
        var result = await _sut.Handle(new CreateTenantCommand("Existing Tenant", "Description"), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldContain(e => e is ConflictError);
        tenantGrainMock.Verify(x => x.GetAsync(), Times.Once);
        tenantGrainMock.Verify(x => x.CreateAsync(It.IsAny<CreateTenantGrainCommand>()), Times.Never);
    }

    private Mock<ITenantGrain> SetupSuccessfulCreate(
        string displayName,
        string systemName,
        string description,
        DateTime? createdAt = null)
    {
        var expectedDto = new ActorDto(
            Guid.CreateVersion7(), displayName, systemName, description, systemName, true, createdAt ?? DateTime.UtcNow, null);
        var tenantGrainMock = new Mock<ITenantGrain>();
        tenantGrainMock.Setup(x => x.CreateAsync(It.IsAny<CreateTenantGrainCommand>()))
            .ReturnsAsync(TenantCreationResult.Success(expectedDto));
        _grainFactoryMock.Setup(x => x.GetGrain<ITenantGrain>(systemName, null)).Returns(tenantGrainMock.Object);
        return tenantGrainMock;
    }

    private Mock<ITenantGrain> SetupExistingTenant(string displayName, string systemName)
    {
        var existingTenant = new ActorDto(
            Guid.CreateVersion7(), displayName, systemName, "Description", systemName, true, DateTime.UtcNow, null);
        var tenantGrainMock = new Mock<ITenantGrain>();
        tenantGrainMock.Setup(x => x.GetAsync()).ReturnsAsync(existingTenant);
        _grainFactoryMock.Setup(x => x.GetGrain<ITenantGrain>(systemName, null)).Returns(tenantGrainMock.Object);
        return tenantGrainMock;
    }

    private static void AddTenantMaps(IMapperConfigurationExpression configuration)
    {
        configuration.AddMaps(typeof(TenantMappingProfile).Assembly);
    }

    [Test]
    public async Task Handle_ShouldReturnValidationError_WhenNameIsInvalidAfterNormalization()
    {
        // Arrange
        const string displayName = "!!!"; // Normalizes to empty string
        var command = new CreateTenantCommand(displayName, "Description");

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldContain(e => e is ValidationError && e.Message == "Tenant name is invalid after normalization");
        _grainFactoryMock.Verify(x => x.GetGrain<ITenantGrain>(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
}