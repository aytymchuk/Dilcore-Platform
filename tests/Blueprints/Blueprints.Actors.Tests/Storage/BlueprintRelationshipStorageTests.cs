using Dilcore.Blueprints.Actors.Storage;
using Dilcore.Blueprints.Store.Entities;
using Dilcore.Blueprints.Store.Repositories;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Orleans.Runtime;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests.Storage;

[TestFixture]
public class BlueprintRelationshipStorageTests
{
    private Mock<IServiceScopeFactory> _scopeFactoryMock = null!;
    private Mock<IServiceScope> _scopeMock = null!;
    private Mock<IServiceProvider> _serviceProviderMock = null!;
    private Mock<IPendingRelationshipChangeRepository> _repositoryMock = null!;
    private BlueprintRelationshipStorage _storage = null!;
    private Guid _tenantId;
    private GrainId _grainId;

    private PendingRelationshipChangeDocument? _savedDocument;

    [SetUp]
    public void SetUp()
    {
        _savedDocument = null;
        _tenantId = Guid.CreateVersion7();
        _grainId = GrainId.Create("entity-relationship", _tenantId.ToString("D"));
        _scopeFactoryMock = new Mock<IServiceScopeFactory>();
        _scopeMock = new Mock<IServiceScope>();
        _serviceProviderMock = new Mock<IServiceProvider>();
        _repositoryMock = new Mock<IPendingRelationshipChangeRepository>();
        SetupScope();
        _storage = new BlueprintRelationshipStorage(_scopeFactoryMock.Object, NullLogger<BlueprintRelationshipStorage>.Instance);
    }

    [Test]
    public async Task ReadWriteClear_WithoutTenantContextResolver_ShouldRoundTripAllFields()
    {
        // Arrange
        SetupRoundTripRepository();
        var expected = CreateFullPendingChange(_tenantId);
        var state = CreateGrainState(expected);

        // Act
        await _storage.WriteStateAsync("relationshipChange", _grainId, state);
        var preservedInstance = state.State.Pending;
        var reloaded = await ReadFreshStateAsync();
        var roundTripped = reloaded.State.Pending!;
        await _storage.ClearStateAsync("relationshipChange", _grainId, reloaded);

        // Assert
        preservedInstance.ShouldBeSameAs(expected);
        AssertRoundTrippedFields(expected, roundTripped);
        _savedDocument.ShouldBeNull();
        reloaded.RecordExists.ShouldBeFalse();
    }

    [Test]
    public async Task ReadStateAsync_WhenDocumentMissing_ShouldSetEmptyState()
    {
        // Arrange
        _repositoryMock
            .Setup(repo => repo.GetByTenantIdAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<PendingRelationshipChangeDocument?>(null));
        var state = new GrainState<EntityRelationshipGrainState>();

        // Act
        await _storage.ReadStateAsync("relationshipChange", _grainId, state);

        // Assert
        state.State.Pending.ShouldBeNull();
        state.RecordExists.ShouldBeFalse();
        state.ETag.ShouldBeNull();
    }

    [Test]
    public async Task WriteStateAsync_WhenPendingIsNull_ShouldDeleteDocument()
    {
        // Arrange
        _repositoryMock
            .Setup(repo => repo.DeleteAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());
        var state = CreateGrainState(null);

        // Act
        await _storage.WriteStateAsync("relationshipChange", _grainId, state);

        // Assert
        _repositoryMock.Verify(repo => repo.DeleteAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(repo => repo.StoreAsync(It.IsAny<PendingRelationshipChangeDocument>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ReadStateAsync_WhenRepositoryFails_ShouldThrow()
    {
        // Arrange
        _repositoryMock
            .Setup(repo => repo.GetByTenantIdAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<PendingRelationshipChangeDocument?>("DB read error"));

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(ReadAsync);

        // Assert
        ex.Message.ShouldContain("Failed to read");
        ex.Message.ShouldContain("DB read error");

        Task ReadAsync() => _storage.ReadStateAsync("relationshipChange", _grainId, new GrainState<EntityRelationshipGrainState>());
    }

    [Test]
    public async Task WriteStateAsync_WhenRepositoryFails_ShouldThrow()
    {
        // Arrange
        _repositoryMock
            .Setup(repo => repo.StoreAsync(It.IsAny<PendingRelationshipChangeDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<PendingRelationshipChangeDocument>("DB write error"));
        var state = CreateGrainState(CreateFullPendingChange(_tenantId));

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(WriteAsync);

        // Assert
        ex.Message.ShouldContain("Failed to write");
        ex.Message.ShouldContain("DB write error");

        Task WriteAsync() => _storage.WriteStateAsync("relationshipChange", _grainId, state);
    }

    [Test]
    public async Task ClearStateAsync_WhenRepositoryFails_ShouldThrow()
    {
        // Arrange
        _repositoryMock
            .Setup(repo => repo.DeleteAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail("DB clear error"));

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(ClearAsync);

        // Assert
        ex.Message.ShouldContain("Failed to clear");
        ex.Message.ShouldContain("DB clear error");

        Task ClearAsync() => _storage.ClearStateAsync("relationshipChange", _grainId, new GrainState<EntityRelationshipGrainState>());
    }

    [Test]
    public async Task ReadStateAsync_WhenStateTypeUnsupported_ShouldThrow()
    {
        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(ReadWrongTypeAsync);

        // Assert
        ex.Message.ShouldContain("No storage handler registered");

        Task ReadWrongTypeAsync() => _storage.ReadStateAsync("wrong", _grainId, new GrainState<EntityDefinitionState>());
    }

    private async Task<GrainState<EntityRelationshipGrainState>> ReadFreshStateAsync()
    {
        var reloaded = new GrainState<EntityRelationshipGrainState>();
        await _storage.ReadStateAsync("relationshipChange", _grainId, reloaded);
        return reloaded;
    }

    private void SetupScope()
    {
        _scopeFactoryMock.Setup(factory => factory.CreateScope()).Returns(_scopeMock.Object);
        _scopeMock.Setup(scope => scope.ServiceProvider).Returns(_serviceProviderMock.Object);
        _serviceProviderMock
            .Setup(provider => provider.GetService(typeof(IPendingRelationshipChangeRepository)))
            .Returns(_repositoryMock.Object);
    }

    private void SetupRoundTripRepository()
    {
        _repositoryMock
            .Setup(repo => repo.StoreAsync(It.IsAny<PendingRelationshipChangeDocument>(), It.IsAny<CancellationToken>()))
            .Returns(StoreDocumentAsync);
        _repositoryMock
            .Setup(repo => repo.GetByTenantIdAsync(_tenantId, It.IsAny<CancellationToken>()))
            .Returns(LoadDocumentAsync);
        _repositoryMock
            .Setup(repo => repo.DeleteAsync(_tenantId, It.IsAny<CancellationToken>()))
            .Returns(ClearDocumentAsync);
    }

    private Task<Result<PendingRelationshipChangeDocument>> StoreDocumentAsync(
        PendingRelationshipChangeDocument document, CancellationToken _)
    {
        _savedDocument = document;
        return Task.FromResult(Result.Ok(document));
    }

    private Task<Result<PendingRelationshipChangeDocument?>> LoadDocumentAsync(Guid _, CancellationToken __) =>
        Task.FromResult(Result.Ok(_savedDocument));

    private Task<Result> ClearDocumentAsync(Guid _, CancellationToken __)
    {
        _savedDocument = null;
        return Task.FromResult(Result.Ok());
    }

    private static GrainState<EntityRelationshipGrainState> CreateGrainState(PendingRelationshipChange? pending) =>
        new() { State = new EntityRelationshipGrainState { Pending = pending } };

    private static PendingRelationshipChange CreateFullPendingChange(Guid tenantId)
    {
        var sourceId = Guid.CreateVersion7();
        var createdAt = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc);
        var (before, after) = CreateReferencePair(sourceId);
        return CreatePendingChange(tenantId, sourceId, before, after, createdAt);
    }

    private static (EntityReferenceGrainDto Before, EntityReferenceGrainDto After) CreateReferencePair(Guid sourceId) =>
        (CreateReference(sourceId, "order", "oldOrders", "buyer", false, "Old orders"),
            CreateReference(sourceId, "order", "orders", "buyer", false, "Orders"));

    private static PendingRelationshipChange CreatePendingChange(
        Guid tenantId, Guid sourceId, EntityReferenceGrainDto before, EntityReferenceGrainDto after, DateTime createdAt) => new()
        {
            ChangeId = Guid.CreateVersion7(),
            TenantId = tenantId,
            TenantName = "acme",
            TenantStorageIdentifier = "acme-db",
            Kind = PendingStepKind.CreateEntity,
            Phase = PendingChangePhase.RollingBack,
            SourceEntityId = sourceId,
            Steps =
            [
                CreateReferenceStep(Guid.CreateVersion7(), before, after),
                CreateEntityStep(sourceId, createdAt)
            ],
            ApplyAttempts = 4,
            RollbackAttempts = 2,
            CreatedAtUtc = createdAt
        };

    private static PendingRelationshipStep CreateReferenceStep(
        Guid targetId, EntityReferenceGrainDto before, EntityReferenceGrainDto after) =>
        new() { Kind = PendingStepKind.RemoveReference, EntityId = targetId, Before = before, After = after, KeepNameFree = true };

    private static PendingRelationshipStep CreateEntityStep(Guid sourceId, DateTime createdAt) =>
        new() { Kind = PendingStepKind.CreateEntity, EntityId = sourceId, EntityToCreate = CreatePlannedEntity(sourceId, createdAt) };

    private static PlannedEntityDefinitionGrainDto CreatePlannedEntity(Guid entityId, DateTime createdAt) => new()
    {
        Id = entityId,
        SchemaName = "order",
        DisplayName = "Order",
        Description = "Customer order",
        IsAbstract = false,
        Fields = [FieldDefinitionGrainDtoFactory.Create("total", "Total", "Number")],
        Tags = ["sales"],
        CreatedAtUtc = createdAt
    };

    private static EntityReferenceGrainDto CreateReference(
        Guid relatedId, string relatedSchema, string schemaName, string reverseSchema, bool ownsLink, string name) => new()
        {
            SchemaName = schemaName,
            ReferenceType = ownsLink ? "ManyToOne" : "OneToMany",
            RelatedEntityDefinitionId = relatedId,
            RelatedEntitySchemaName = relatedSchema,
            ReverseSchemaName = reverseSchema,
            OwnsLink = ownsLink,
            Name = name,
            Description = "Description",
            RelationshipId = Guid.CreateVersion7()
        };

    private static void AssertRoundTrippedFields(PendingRelationshipChange expected, PendingRelationshipChange actual)
    {
        actual.ChangeId.ShouldBe(expected.ChangeId);
        actual.TenantId.ShouldBe(expected.TenantId);
        actual.TenantName.ShouldBe(expected.TenantName);
        actual.TenantStorageIdentifier.ShouldBe(expected.TenantStorageIdentifier);
        actual.Kind.ShouldBe(expected.Kind);
        actual.Phase.ShouldBe(expected.Phase);
        actual.SourceEntityId.ShouldBe(expected.SourceEntityId);
        actual.ApplyAttempts.ShouldBe(expected.ApplyAttempts);
        actual.RollbackAttempts.ShouldBe(expected.RollbackAttempts);
        actual.CreatedAtUtc.ShouldBe(expected.CreatedAtUtc);
        AssertRoundTrippedSteps(expected.Steps, actual.Steps);
    }

    private static void AssertRoundTrippedSteps(
        List<PendingRelationshipStep> expected,
        List<PendingRelationshipStep> actual)
    {
        actual.Count.ShouldBe(2);
        actual[0].EntityId.ShouldBe(expected[0].EntityId);
        actual[0].Kind.ShouldBe(PendingStepKind.RemoveReference);
        actual[0].KeepNameFree.ShouldBeTrue();
        actual[0].Before!.SchemaName.ShouldBe("oldOrders");
        actual[0].After!.SchemaName.ShouldBe("orders");
        actual[1].EntityId.ShouldBe(expected[1].EntityId);
        actual[1].Kind.ShouldBe(PendingStepKind.CreateEntity);
        AssertRoundTrippedEntity(expected[1].EntityToCreate!, actual[1].EntityToCreate!);
    }

    private static void AssertRoundTrippedEntity(
        PlannedEntityDefinitionGrainDto expected,
        PlannedEntityDefinitionGrainDto actual)
    {
        actual.Id.ShouldBe(expected.Id);
        actual.SchemaName.ShouldBe("order");
        actual.DisplayName.ShouldBe("Order");
        actual.Description.ShouldBe("Customer order");
        actual.Fields.Single().SchemaName.ShouldBe("total");
        actual.Tags.ShouldBe(["sales"]);
        actual.CreatedAtUtc.ShouldBe(expected.CreatedAtUtc);
    }
}