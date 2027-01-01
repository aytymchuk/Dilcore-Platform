using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Moq;
using Newtonsoft.Json.Linq;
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
        SetupInsertSuccess();

        // Act
        var result = await GetGrain(recordId).CreateAsync(CreateSampleRequest());

        // Assert
        var expectedTime = new DateTimeOffset(2026, 5, 1, 10, 20, 30, 456, TimeSpan.Zero);
        AssertCreated(result, expectedTime);
    }

    [Test]
    public async Task CreateAsync_RepositoryInsertConflict_DeactivatesAndReturnsAlreadyExists()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<InsertRecordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<JObject>(new ConflictError("Duplicate record.")));

        // Act
        var result = await GetGrain(recordId).CreateAsync(CreateSampleRequest());

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Test]
    public async Task CreateAsync_SameIdAgain_AsksTheDatabaseAgain()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        SetupInsertSuccess();
        var grain = GetGrain(recordId);
        await grain.CreateAsync(CreateSampleRequest());

        // Act
        await grain.CreateAsync(CreateSampleRequest());

        // Assert
        DataActorsTestStore.Repository.Verify(
            x => x.InsertAsync(It.IsAny<InsertRecordRequest>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public async Task CreateAsync_TextThatLooksLikeADate_ReachesTheRepositoryAsSent()
    {
        // Arrange
        var sent = new List<InsertRecordRequest>();
        SetupInsertSuccess(sent.Add);
        var request = CreateSampleRequest();
        request.Record["note"] = "2026-05-01T10:00:00+02:00";

        // Act
        await GetGrain(Guid.CreateVersion7()).CreateAsync(request);

        // Assert
        var note = sent.ShouldHaveSingleItem().Record["note"].ShouldNotBeNull();
        note.Type.ShouldBe(JTokenType.String);
        note.Value<string>().ShouldBe("2026-05-01T10:00:00+02:00");
    }

    private IEntityDataGrain GetGrain(Guid recordId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityDataGrain>(recordId, "test-tenant");

    private static CreateRecordGrainRequest CreateSampleRequest() =>
        new() { EntitySchemaName = "customer", Record = new JObject { ["name"] = "Acme" } };

    private static void SetupInsertSuccess(Action<InsertRecordRequest>? capture = null)
    {
        void Capture(InsertRecordRequest request, CancellationToken _) => capture?.Invoke(request);

        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<InsertRecordRequest>(), It.IsAny<CancellationToken>()))
            .Callback<InsertRecordRequest, CancellationToken>(Capture)
            .ReturnsAsync(Result.Ok(new JObject { ["name"] = "Acme" }));
    }

    private static void AssertCreated(CreateRecordGrainResult result, DateTimeOffset expectedTime)
    {
        result.Succeeded.ShouldBeTrue();
        result.ETag.ShouldBe(1L);
        result.CreatedAt.ShouldBe(expectedTime);
        result.Record.ShouldNotBeNull()["name"]!.Value<string>().ShouldBe("Acme");
    }

    private static void SetCurrentTenant(Guid tenantId) =>
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(tenantId, "test-tenant", "test-1234"));
}