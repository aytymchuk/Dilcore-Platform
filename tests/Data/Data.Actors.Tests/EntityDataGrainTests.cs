using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Moq;
using Orleans.Runtime;
using Shouldly;

namespace Dilcore.Data.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDataGrainTests
{
    private readonly Guid _tenantId = Guid.CreateVersion7();
    private DataActorsClusterFixture _fixture = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new DataActorsClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [SetUp]
    public void SetUp()
    {
        DataActorsTestStore.Reset();
        SetCurrentTenant(_tenantId);
    }

    [TearDown]
    public void TearDown() => RequestContext.Clear();

    [Test]
    public async Task CreateAsync_NewRecord_PersistsWithETagOneAndMillisecondTimestamps()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        DataActorsTestStore.Clock.SetUtcNow(new DateTimeOffset(2026, 5, 1, 10, 20, 30, 456, 789, TimeSpan.Zero));
        SetupMissingThenInsertSuccess("customer", recordId);

        // Act
        var result = await GetGrain(_tenantId, "customer", recordId).CreateAsync(CreateSampleRequest());

        // Assert
        var expectedTime = new DateTimeOffset(2026, 5, 1, 10, 20, 30, 456, TimeSpan.Zero);
        AssertCreated(result, recordId, expectedTime);
    }

    [Test]
    public async Task CreateAsync_AlreadyExistingInStorageOnActivation_ReturnsAlreadyExists()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        var now = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);
        var existing = new StoredRecord(recordId, 1L, now, now, "{\"name\":\"Acme\"}");
        DataActorsTestStore.Repository
            .Setup(x => x.GetByIdAsync("customer", recordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<StoredRecord?>(existing));

        // Act
        var result = await GetGrain(_tenantId, "customer", recordId).CreateAsync(CreateSampleRequest());

        // Assert
        result.Succeeded.ShouldBeFalse();
        result.ErrorCode.ShouldBe(CreateRecordGrainResult.AlreadyExistsCode);
    }

    [Test]
    public async Task CreateAsync_RepositoryInsertConflict_DeactivatesAndReturnsAlreadyExists()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        SetupMissingOnRead("customer", recordId);
        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<InsertRecordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<StoredRecord>(new ConflictError("Duplicate record.")));

        // Act
        var result = await GetGrain(_tenantId, "customer", recordId).CreateAsync(CreateSampleRequest());

        // Assert
        result.Succeeded.ShouldBeFalse();
        result.ErrorCode.ShouldBe(CreateRecordGrainResult.AlreadyExistsCode);
    }

    [Test]
    public async Task CreateAsync_TenantMismatch_ThrowsInvalidOperationException()
    {
        // Arrange
        var otherTenant = Guid.CreateVersion7();
        var recordId = Guid.CreateVersion7();

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(InvokeWithWrongTenantAsync);

        Task InvokeWithWrongTenantAsync() =>
            GetGrain(otherTenant, "customer", recordId).CreateAsync(CreateSampleRequest());
    }

    private IEntityDataGrain GetGrain(Guid tenantId, string schemaName, Guid recordId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityDataGrain>(
            RecordGrainKey.Format(tenantId, schemaName, recordId));

    private static CreateRecordGrainRequest CreateSampleRequest() =>
        new()
        {
            DataJson = "{\"name\":\"Acme\"}",
            Fields = [new RecordFieldSchema("name", RecordFieldType.String)]
        };

    private static void SetupMissingOnRead(string schemaName, Guid recordId)
    {
        DataActorsTestStore.Repository
            .Setup(x => x.GetByIdAsync(schemaName, recordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<StoredRecord?>(null));
    }

    private static void SetupMissingThenInsertSuccess(string schemaName, Guid recordId)
    {
        SetupMissingOnRead(schemaName, recordId);
        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<InsertRecordRequest>(), It.IsAny<CancellationToken>()))
            .Returns<InsertRecordRequest, CancellationToken>(EchoStoredRecordAsync);
    }

    private static Task<Result<StoredRecord>> EchoStoredRecordAsync(InsertRecordRequest req, CancellationToken _) =>
        Task.FromResult(Result.Ok(new StoredRecord(req.Id, req.ETag, req.CreatedAt, req.UpdatedAt, req.DataJson)));

    private static void AssertCreated(CreateRecordGrainResult result, Guid recordId, DateTimeOffset expectedTime)
    {
        result.Succeeded.ShouldBeTrue();
        result.Id.ShouldBe(recordId);
        result.ETag.ShouldBe(1L);
        result.CreatedAt.ShouldBe(expectedTime);
        result.UpdatedAt.ShouldBe(expectedTime);
        result.DataJson.ShouldBe("{\"name\":\"Acme\"}");
    }

    private static void SetCurrentTenant(Guid tenantId) =>
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(tenantId, "test-tenant", "test-1234"));
}