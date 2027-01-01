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
    public async Task CreateAsync_NewRecord_PersistsWithTheTimeAsETagAndMillisecondTimestamps()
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
            .Setup(x => x.InsertAsync(It.IsAny<WriteRecordRequest>(), It.IsAny<CancellationToken>()))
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
            x => x.InsertAsync(It.IsAny<WriteRecordRequest>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public async Task CreateAsync_TextThatLooksLikeADate_ReachesTheRepositoryAsSent()
    {
        // Arrange
        var sent = new List<WriteRecordRequest>();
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

    [Test]
    public async Task GetAsync_StoredRecord_IsReadOnceAndThenAnsweredFromState()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        SetupFind("customer", recordId, "Acme");
        var grain = GetGrain(recordId);

        // Act
        await grain.GetAsync("customer");
        var result = await grain.GetAsync("customer");

        // Assert
        var record = result.ShouldNotBeNull();
        record.ETag.ShouldBe(3L);
        record.UpdatedAt.ShouldBe(record.CreatedAt.AddHours(1));
        record.Record["name"]!.Value<string>().ShouldBe("Acme");
        VerifyFinds(Times.Once());
    }

    [Test]
    public async Task GetAsync_AfterCreate_IsAnsweredFromState()
    {
        // Arrange
        SetupInsertSuccess();
        var grain = GetGrain(Guid.CreateVersion7());
        await grain.CreateAsync(CreateSampleRequest());

        // Act
        var result = await grain.GetAsync("customer");

        // Assert
        var record = result.ShouldNotBeNull();
        record.ETag.ShouldBe(record.CreatedAt.ToUnixTimeMilliseconds());
        record.UpdatedAt.ShouldBe(record.CreatedAt);
        VerifyFinds(Times.Never());
    }

    [Test]
    public async Task GetAsync_UnknownRecord_ReturnsNullAndAsksAgainTheNextTime()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        SetupFind("customer", recordId, name: null);
        var grain = GetGrain(recordId);

        // Act
        var first = await grain.GetAsync("customer");
        var second = await grain.GetAsync("customer");

        // Assert
        first.ShouldBeNull();
        second.ShouldBeNull();
        VerifyFinds(Times.Exactly(2));
    }

    [Test]
    public async Task GetAsync_SameIdInAnotherEntity_DoesNotAnswerTheHeldRecord()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        SetupFind("customer", recordId, "Acme");
        SetupFind("order", recordId, "Desk");
        var grain = GetGrain(recordId);
        await grain.GetAsync("customer");

        // Act
        var result = await grain.GetAsync("order");

        // Assert
        result.ShouldNotBeNull().Record["name"]!.Value<string>().ShouldBe("Desk");
    }

    [Test]
    public async Task GetAsync_AfterARefusedCreate_AsksTheDatabase()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        SetupFind("customer", recordId, "Acme");
        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<WriteRecordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<JObject>(new ConflictError("Duplicate record.")));
        var grain = GetGrain(recordId);
        await grain.CreateAsync(CreateSampleRequest());

        // Act
        var result = await grain.GetAsync("customer");

        // Assert
        result.ShouldNotBeNull().ETag.ShouldBe(3L);
    }

    [Test]
    public async Task GetAsync_RepositoryFailure_Throws()
    {
        // Arrange
        DataActorsTestStore.Repository
            .Setup(x => x.FindAsync("customer", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<StoredRecord?>(new UnexpectedError("Record storage operation failed.")));

        // Act & Assert
        await Should.ThrowAsync<OrleansException>(GetAsync);

        Task<RecordGrainResult?> GetAsync() => GetGrain(Guid.CreateVersion7()).GetAsync("customer");
    }

    private static void SetupFind(string entity, Guid recordId, string? name)
    {
        var createdAt = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);
        var stored = name is null
            ? null
            : new StoredRecord(3, createdAt, createdAt.AddHours(1), new JObject { ["name"] = name });

        DataActorsTestStore.Repository
            .Setup(x => x.FindAsync(entity, recordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(stored));
    }

    private static void VerifyFinds(Times times) =>
        DataActorsTestStore.Repository.Verify(
            x => x.FindAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), times);

    private IEntityDataGrain GetGrain(Guid recordId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityDataGrain>(recordId, "test-tenant");

    private static CreateRecordGrainRequest CreateSampleRequest() =>
        new() { EntitySchemaName = "customer", Record = new JObject { ["name"] = "Acme" } };

    private static void SetupInsertSuccess(Action<WriteRecordRequest>? capture = null)
    {
        void Capture(WriteRecordRequest request, CancellationToken _) => capture?.Invoke(request);

        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<WriteRecordRequest>(), It.IsAny<CancellationToken>()))
            .Callback<WriteRecordRequest, CancellationToken>(Capture)
            .ReturnsAsync(Result.Ok(new JObject { ["name"] = "Acme" }));
    }

    private static void AssertCreated(CreateRecordGrainResult result, DateTimeOffset expectedTime)
    {
        result.Succeeded.ShouldBeTrue();
        result.ETag.ShouldBe(expectedTime.ToUnixTimeMilliseconds());
        result.CreatedAt.ShouldBe(expectedTime);
        result.Record.ShouldNotBeNull()["name"]!.Value<string>().ShouldBe("Acme");
    }

    private static void SetCurrentTenant(Guid tenantId) =>
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(tenantId, "test-tenant", "test-1234"));
}