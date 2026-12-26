using AutoMapper;
using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Actors.Storage;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Orleans;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests.Storage;

[TestFixture]
[NonParallelizable]
public class BlueprintDefinitionStorageTests
{
    private ClusterFixture _clusterFixture = null!;
    private Mock<IServiceScopeFactory> _scopeFactoryMock = null!;
    private Mock<IServiceScope> _scopeMock = null!;
    private Mock<IServiceProvider> _serviceProviderMock = null!;
    private Mock<IEntityDefinitionRepository> _repositoryMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private ILogger<BlueprintDefinitionStorage> _logger = null!;
    private BlueprintDefinitionStorage _storage = null!;
    private Mock<IGrainState<EntityDefinitionState>> _grainStateMock = null!;
    private readonly Guid _entityId = Guid.CreateVersion7();
    private readonly Guid _tenantId = EntityDefinitionGrainSetup.TenantId;
    private GrainId _grainId;
    private Mock<ITenantContextResolver> _tenantContextResolverMock = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _clusterFixture = new ClusterFixture();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _clusterFixture.Dispose();
    }

    [SetUp]
    public void SetUp()
    {
        _grainId = EntityDefinitionGrainSetup.GetGrain(_clusterFixture.Cluster, _entityId).GetGrainId();

        _scopeFactoryMock = new Mock<IServiceScopeFactory>();
        _scopeMock = new Mock<IServiceScope>();
        _serviceProviderMock = new Mock<IServiceProvider>();
        _repositoryMock = new Mock<IEntityDefinitionRepository>();
        _mapperMock = new Mock<IMapper>();
        _logger = new LoggerFactory([NullLoggerProvider.Instance]).CreateLogger<BlueprintDefinitionStorage>();
        _grainStateMock = new Mock<IGrainState<EntityDefinitionState>>();
        _tenantContextResolverMock = new Mock<ITenantContextResolver>();
        SetupTenant(_tenantId);
        SetupScope();
        CreateStorage();
    }

    private void SetupScope()
    {
        _scopeFactoryMock.Setup(x => x.CreateScope()).Returns(_scopeMock.Object);
        _scopeMock.Setup(x => x.ServiceProvider).Returns(_serviceProviderMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IEntityDefinitionRepository))).Returns(_repositoryMock.Object);
    }

    private void CreateStorage()
    {
        _storage = new BlueprintDefinitionStorage(
            _scopeFactoryMock.Object,
            _mapperMock.Object,
            _logger,
            _tenantContextResolverMock.Object);
    }

    [Test]
    public async Task ReadStateAsync_ShouldLoadState_WhenEntityExists()
    {
        // Arrange
        var entity = BlueprintDefinitionStorageTestData.CreateEntity(_entityId);
        SetupRepositoryGet(Result.Ok<EntityDefinition?>(entity));
        var state = BlueprintDefinitionStorageTestData.CreateState(_entityId);
        _mapperMock.Setup(x => x.Map<EntityDefinitionState>(entity)).Returns(state);

        // Act
        await _storage.ReadStateAsync("entityDefinition", _grainId, _grainStateMock.Object);

        // Assert
        AssertLoadedState(state);
    }

    [Test]
    public async Task ReadStateAsync_ShouldSetDefaultState_WhenEntityNotFound()
    {
        // Arrange
        SetupRepositoryGet(Result.Ok<EntityDefinition?>(null));

        // Act
        await _storage.ReadStateAsync("entityDefinition", _grainId, _grainStateMock.Object);

        // Assert
        _grainStateMock.VerifySet(AssignAnyState);
        _grainStateMock.VerifySet(SetRecordExistsFalse);
        _grainStateMock.VerifySet(SetETagNull);
    }

    [Test]
    public async Task ReadStateAsync_ShouldThrow_WhenRepositoryFails()
    {
        // Arrange
        SetupRepositoryGet(Result.Fail<EntityDefinition?>("DB error"));

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(ReadMissingStateAsync);

        // Assert
        ex.Message.ShouldContain("Failed to read");
        ex.Message.ShouldContain("DB error");

        Task ReadMissingStateAsync()
        {
            return _storage.ReadStateAsync("entityDefinition", _grainId, _grainStateMock.Object);
        }
    }

    [Test]
    public async Task WriteStateAsync_ShouldStoreEntity_WhenStateIsValid()
    {
        // Arrange
        var state = BlueprintDefinitionStorageTestData.CreateState(_entityId);

        _grainStateMock.SetupGet(x => x.State).Returns(state);
        var entity = BlueprintDefinitionStorageTestData.CreateEntity(_entityId);
        SetupSuccessfulStore(state, entity);

        // Act
        await _storage.WriteStateAsync("entityDefinition", _grainId, _grainStateMock.Object);

        // Assert
        _repositoryMock.Verify(x => x.StoreAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
        _grainStateMock.VerifySet(SetRecordExistsTrue);
        _grainStateMock.VerifySet(SetETagTwo);
    }

    [Test]
    public async Task WriteStateAsync_ShouldThrow_WhenRepositoryFails()
    {
        // Arrange
        SetupFailingStore();

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(WriteInvalidStateAsync);

        // Assert
        ex.Message.ShouldContain("Failed to write");
        ex.Message.ShouldContain("DB error");

        Task WriteInvalidStateAsync()
        {
            return _storage.WriteStateAsync("entityDefinition", _grainId, _grainStateMock.Object);
        }
    }

    [Test]
    public async Task ClearStateAsync_ShouldDeleteEntity_WhenCalled()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.DeleteAsync(_entityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());

        // Act
        await _storage.ClearStateAsync("entityDefinition", _grainId, _grainStateMock.Object);

        // Assert
        _repositoryMock.Verify(x => x.DeleteAsync(_entityId, It.IsAny<CancellationToken>()), Times.Once);
        _grainStateMock.VerifySet(SetRecordExistsFalse);
        _grainStateMock.VerifySet(SetETagNull);
    }

    [Test]
    public async Task ClearStateAsync_ShouldThrow_WhenRepositoryFails()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.DeleteAsync(_entityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail("DB error"));

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(ClearStateAsync);

        // Assert
        ex.Message.ShouldContain("Failed to clear");
        ex.Message.ShouldContain("DB error");

        Task ClearStateAsync()
        {
            return _storage.ClearStateAsync("entityDefinition", _grainId, _grainStateMock.Object);
        }
    }

    [Test]
    public async Task ReadStateAsync_ShouldThrow_WhenTenantIsMissing()
    {
        // Arrange
        SetupMissingTenant();

        // Act
        await Should.ThrowAsync<TenantNotResolvedException>(ReadStateAsync);

        // Assert
        _repositoryMock.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ReadStateAsync_ShouldThrow_WhenTenantDoesNotMatchKey()
    {
        // Arrange
        SetupTenant(Guid.CreateVersion7());

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(ReadStateAsync);

        // Assert
        ex.Message.ShouldContain("does not match");
        _repositoryMock.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task WriteStateAsync_ShouldThrow_WhenTenantDoesNotMatchKey()
    {
        // Arrange
        SetupTenant(Guid.CreateVersion7());
        _grainStateMock.SetupGet(x => x.State).Returns(BlueprintDefinitionStorageTestData.CreateState(_entityId));

        // Act
        await Should.ThrowAsync<InvalidOperationException>(WriteStateAsync);

        // Assert
        _repositoryMock.Verify(x => x.StoreAsync(It.IsAny<EntityDefinition>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ClearStateAsync_ShouldThrow_WhenTenantDoesNotMatchKey()
    {
        // Arrange
        SetupTenant(Guid.CreateVersion7());

        // Act
        await Should.ThrowAsync<InvalidOperationException>(ClearStateAsync);

        // Assert
        _repositoryMock.Verify(x => x.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void SetupTenant(Guid tenantId)
    {
        ITenantContext? tenantContext = new TenantContext(tenantId, "tenant", "storage");
        _tenantContextResolverMock
            .Setup(x => x.TryResolve(out tenantContext))
            .Returns(true);
    }

    private void SetupMissingTenant()
    {
        ITenantContext? tenantContext = null;
        _tenantContextResolverMock
            .Setup(x => x.TryResolve(out tenantContext))
            .Returns(false);
    }

    private Task ReadStateAsync()
    {
        return _storage.ReadStateAsync("entityDefinition", _grainId, _grainStateMock.Object);
    }

    private Task WriteStateAsync()
    {
        return _storage.WriteStateAsync("entityDefinition", _grainId, _grainStateMock.Object);
    }

    private Task ClearStateAsync()
    {
        return _storage.ClearStateAsync("entityDefinition", _grainId, _grainStateMock.Object);
    }

    private void SetupRepositoryGet(Result<EntityDefinition?> result)
    {
        _repositoryMock
            .Setup(x => x.GetByIdAsync(_entityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }

    private void SetupFailingStore()
    {
        var state = new EntityDefinitionState { Id = _entityId, SchemaName = "myEntity", DisplayName = "My Entity" };
        _grainStateMock.SetupGet(x => x.State).Returns(state);
        var entity = new EntityDefinition(fields: null) { Id = _entityId, SchemaName = "myEntity", DisplayName = "My Entity" };
        _mapperMock.Setup(x => x.Map<EntityDefinition>(state)).Returns(entity);
        _repositoryMock
            .Setup(x => x.StoreAsync(It.IsAny<EntityDefinition>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<EntityDefinition>("DB error"));
    }

    private void SetupSuccessfulStore(EntityDefinitionState state, EntityDefinition entity)
    {
        _mapperMock.Setup(x => x.Map<EntityDefinition>(state)).Returns(entity);
        var storedEntity = entity with { ETag = 2 };
        _repositoryMock
            .Setup(x => x.StoreAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(storedEntity));
        var updatedState = BlueprintDefinitionStorageTestData.CreateState(_entityId, 2);
        _mapperMock.Setup(x => x.Map<EntityDefinitionState>(storedEntity)).Returns(updatedState);
    }

    private void AssertLoadedState(EntityDefinitionState state)
    {
        _grainStateMock.VerifySet(AssignLoadedState);
        _grainStateMock.VerifySet(SetRecordExistsTrue);
        _grainStateMock.VerifySet(SetETagOne);

        void AssignLoadedState(IGrainState<EntityDefinitionState> grainState)
        {
            grainState.State = state;
        }
    }

    private static void AssignAnyState(IGrainState<EntityDefinitionState> grainState)
    {
        grainState.State = It.IsAny<EntityDefinitionState>();
    }

    private static void SetRecordExistsFalse(IGrainState<EntityDefinitionState> grainState)
    {
        grainState.RecordExists = false;
    }

    private static void SetRecordExistsTrue(IGrainState<EntityDefinitionState> grainState)
    {
        grainState.RecordExists = true;
    }

    private static void SetETagNull(IGrainState<EntityDefinitionState> grainState)
    {
        grainState.ETag = null;
    }

    private static void SetETagOne(IGrainState<EntityDefinitionState> grainState)
    {
        grainState.ETag = "1";
    }

    private static void SetETagTwo(IGrainState<EntityDefinitionState> grainState)
    {
        grainState.ETag = "2";
    }
}