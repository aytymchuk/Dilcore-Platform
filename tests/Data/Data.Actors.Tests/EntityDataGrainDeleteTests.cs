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
public class EntityDataGrainDeleteTests
{
    private bool _isDeleted;
    private DataActorsClusterFixture _fixture = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new DataActorsClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [SetUp]
    public void SetUp()
    {
        DataActorsTestStore.Reset();
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(Guid.CreateVersion7(), "test-tenant", "test-1234"));
        _isDeleted = false;
        SetupFind();
    }

    [TearDown]
    public void TearDown() => RequestContext.Clear();

    [Test]
    public async Task DeleteAsync_CurrentETag_DeletesTheRecordOfThatETag()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        SetupDelete(Result.Ok());

        // Act
        var result = await GetGrain(id).DeleteAsync("customer", 3);

        // Assert
        result.IsDeleted.ShouldBeTrue();
        DataActorsTestStore.Repository.Verify(
            x => x.DeleteAsync("customer", id, 3, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DeleteAsync_ThenAnyCall_FindsNoRecord()
    {
        // Arrange
        var grain = GetGrain(Guid.CreateVersion7());
        SetupDelete(Result.Ok());
        await grain.DeleteAsync("customer", 3);

        // Act
        var read = await grain.GetAsync("customer");
        var updated = await grain.UpdateAsync(Change(3));
        var deleted = await grain.DeleteAsync("customer", 3);

        // Assert
        read.ShouldBeNull();
        updated.Record.ShouldBeNull();
        updated.IsOutdated.ShouldBeFalse();
        deleted.IsDeleted.ShouldBeFalse();
        deleted.IsOutdated.ShouldBeFalse();
    }

    [Test]
    public async Task DeleteAsync_OldETag_IsOutdatedAndDeletesNothing()
    {
        // Act
        var result = await GetGrain(Guid.CreateVersion7()).DeleteAsync("customer", 2);

        // Assert
        result.IsOutdated.ShouldBeTrue();
        result.IsDeleted.ShouldBeFalse();
        VerifyNothingDeleted();
    }

    [Test]
    public async Task DeleteAsync_UnknownRecord_ReturnsNotFound()
    {
        // Act
        var result = await GetGrain(Guid.CreateVersion7()).DeleteAsync("order", 3);

        // Assert
        result.IsDeleted.ShouldBeFalse();
        result.IsOutdated.ShouldBeFalse();
        VerifyNothingDeleted();
    }

    [Test]
    public async Task DeleteAsync_RefusedDelete_IsOutdatedAndReadsTheDatabaseAgain()
    {
        // Arrange
        SetupDelete(Result.Fail(new ConflictError("Outdated.")));
        var id = Guid.CreateVersion7();
        var grain = GetGrain(id);

        // Act
        var result = await grain.DeleteAsync("customer", 3);
        var read = await grain.GetAsync("customer");

        // Assert
        result.IsOutdated.ShouldBeTrue();
        read.ShouldNotBeNull();
        DataActorsTestStore.Repository.Verify(
            x => x.FindAsync("customer", id, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public async Task DeleteAsync_FailedDelete_Throws()
    {
        // Arrange
        SetupDelete(Result.Fail(new UnexpectedError("Failed.")));
        var grain = GetGrain(Guid.CreateVersion7());

        // Act & Assert
        await Should.ThrowAsync<OrleansException>(DeleteAsync);

        Task<DeleteRecordGrainResult> DeleteAsync() => grain.DeleteAsync("customer", 3);
    }

    [Test]
    public async Task DeleteAsync_ETagOfARecordReplacedUnderTheSameId_IsOutdated()
    {
        // Arrange
        var grain = GetGrain(Guid.CreateVersion7());
        SetupInsert();
        var first = await grain.CreateAsync(NewRecord());
        DataActorsTestStore.Clock.SetUtcNow(DataActorsTestStore.Clock.GetUtcNow().AddMilliseconds(1));
        var second = await grain.CreateAsync(NewRecord());

        // Act
        var result = await grain.DeleteAsync("customer", first.ETag);

        // Assert
        second.ETag.ShouldNotBe(first.ETag);
        result.IsOutdated.ShouldBeTrue();
        VerifyNothingDeleted();
    }

    private static CreateRecordGrainRequest NewRecord() => new() { EntitySchemaName = "customer", Record = [] };

    private static void SetupInsert() =>
        DataActorsTestStore.Repository
            .Setup(x => x.InsertAsync(It.IsAny<WriteRecordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(new JObject()));

    private static UpdateRecordGrainRequest Change(long eTag) =>
        new() { EntitySchemaName = "customer", ETag = eTag, Changes = [] };

    private static void VerifyNothingDeleted() =>
        DataActorsTestStore.Repository.Verify(
            x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<CancellationToken>()),
            Times.Never);

    private IEntityDataGrain GetGrain(Guid recordId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityDataGrain>(recordId, "test-tenant");

    private void SetupFind() =>
        DataActorsTestStore.Repository
            .Setup(x => x.FindAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Func<string, Guid, CancellationToken, Result<StoredRecord?>>)Find);

    private Result<StoredRecord?> Find(string entity, Guid id, CancellationToken _)
    {
        var isStored = entity == "customer" && _isDeleted is false;
        var stored = new StoredRecord(3, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, new JObject());

        return Result.Ok<StoredRecord?>(isStored ? stored : null);
    }

    private void SetupDelete(Result answer)
    {
        void Remember(string entity, Guid id, long eTag, CancellationToken token) => _isDeleted = answer.IsSuccess;

        DataActorsTestStore.Repository
            .Setup(x => x.DeleteAsync(
                It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Callback<string, Guid, long, CancellationToken>(Remember)
            .ReturnsAsync(answer);
    }
}