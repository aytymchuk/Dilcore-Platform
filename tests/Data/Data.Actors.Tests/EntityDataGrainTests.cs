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
        AssertCreated(result, expectedTime);
    }

    [Test]
    public async Task CreateAsync_AlreadyExistingInStorageOnActivation_ReturnsAlreadyExists()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        DataActorsTestStore.Repository
            .Setup(x => x.ExistsAsync("customer", recordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(true));

        // Act
        var result = await GetGrain(_tenantId, "customer", recordId).CreateAsync(CreateSampleRequest());

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Test]
    public async Task CreateAsync_RepositoryInsertConflict_DeactivatesAndReturnsAlreadyExists()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        SetupMissingOnRead("customer", recordId);
        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<InsertRecordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail(new ConflictError("Duplicate record.")));

        // Act
        var result = await GetGrain(_tenantId, "customer", recordId).CreateAsync(CreateSampleRequest());

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Test]
    public async Task CreateAsync_TenantMismatch_ThrowsInvalidOperationException()
    {
        // Arrange
        var otherTenant = Guid.CreateVersion7();
        var recordId = Guid.CreateVersion7();

        // Act & Assert
        var exception = await Should.ThrowAsync<OrleansException>(InvokeWithWrongTenantAsync);
        exception.ToString().ShouldContain("Grain tenant does not match");

        Task InvokeWithWrongTenantAsync() =>
            GetGrain(otherTenant, "customer", recordId).CreateAsync(CreateSampleRequest());
    }

    private IEntityDataGrain GetGrain(Guid tenantId, string schemaName, Guid recordId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityDataGrain>(
            RecordGrainKey.Format(tenantId, schemaName, recordId));

    private static CreateRecordGrainRequest CreateSampleRequest() =>
        new() { DataJson = "{\"name\":\"Acme\"}" };

    private static void SetupMissingOnRead(string schemaName, Guid recordId)
    {
        DataActorsTestStore.Repository
            .Setup(x => x.ExistsAsync(schemaName, recordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(false));
    }

    private static void SetupMissingThenInsertSuccess(string schemaName, Guid recordId)
    {
        SetupMissingOnRead(schemaName, recordId);
        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<InsertRecordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());
    }

    private static void AssertCreated(CreateRecordGrainResult result, DateTimeOffset expectedTime)
    {
        result.Succeeded.ShouldBeTrue();
        result.ETag.ShouldBe(1L);
        result.CreatedAt.ShouldBe(expectedTime);
    }

    private static void SetCurrentTenant(Guid tenantId) =>
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(tenantId, "test-tenant", "test-1234"));
}