using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using FluentResults;
using Moq;
using Newtonsoft.Json.Linq;
using Orleans.Runtime;
using Shouldly;

namespace Dilcore.Data.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDataGrainLinkTests
{
    private static readonly Guid Order = Guid.CreateVersion7();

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
    }

    [TearDown]
    public void TearDown() => RequestContext.Clear();

    [Test]
    public async Task CreateAsync_WithLinks_WritesThemTogetherAndAnswersTheChangedRecords()
    {
        // Arrange
        SetupWrite(Result.Ok<IReadOnlyList<Guid>>([Order]));
        var id = Guid.CreateVersion7();

        // Act
        var result = await GetGrain(id).CreateAsync(CreateRequest());

        // Assert
        result.Succeeded.ShouldBeTrue();
        result.ChangedRecords.ShouldBe([Order]);
        result.Record!["id"]!.Value<string>().ShouldBe(id.ToString("D"));
        VerifyNoPlainInsert();
    }

    [Test]
    public async Task CreateAsync_TakenLink_AnswersTheRefusal()
    {
        // Arrange
        SetupWrite(Result.Fail<IReadOnlyList<Guid>>(new LinkTakenError("orderIds")));

        // Act
        var result = await GetGrain(Guid.CreateVersion7()).CreateAsync(CreateRequest());

        // Assert
        result.Succeeded.ShouldBeFalse();
        result.Refusal.ShouldBe(new LinkRefusal { Field = "orderIds", IsTaken = true });
    }

    [Test]
    public async Task CreateAsync_MissingLink_AnswersTheRefusal()
    {
        // Arrange
        SetupWrite(Result.Fail<IReadOnlyList<Guid>>(new LinkMissingError("orderIds", Order)));

        // Act
        var result = await GetGrain(Guid.CreateVersion7()).CreateAsync(CreateRequest());

        // Assert
        result.Refusal.ShouldBe(new LinkRefusal { Field = "orderIds", Id = Order });
    }

    [Test]
    public async Task CreateAsync_ChangingItself_ReadsTheRecordAgain()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        SetupWrite(Result.Ok<IReadOnlyList<Guid>>([id]));
        SetupFind(id, 9);

        // Act
        var result = await GetGrain(id).CreateAsync(CreateRequest());

        // Assert
        result.ETag.ShouldBe(9);
    }

    [Test]
    public async Task ReloadAsync_DropsTheHeldRecord()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var grain = GetGrain(id);
        SetupFind(id, 1);
        await grain.GetAsync("customer");
        SetupFind(id, 2);

        // Act
        await grain.ReloadAsync();
        var read = await grain.GetAsync("customer");

        // Assert
        read.ShouldNotBeNull().ETag.ShouldBe(2);
    }

    private static CreateRecordGrainRequest CreateRequest() =>
        new()
        {
            EntitySchemaName = "customer",
            Record = [],
            Links = [new InboundLinkSet("orderIds", "order", "customerId", [Order])]
        };

    private IEntityDataGrain GetGrain(Guid recordId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityDataGrain>(recordId, "test-tenant");

    private static void SetupFind(Guid id, long eTag)
    {
        var record = new JObject { ["id"] = id.ToString("D") };
        var stored = new StoredRecord(eTag, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, record);
        DataActorsTestStore.Repository
            .Setup(x => x.FindAsync("customer", id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<StoredRecord?>(stored));
    }

    private static void SetupWrite(Result<IReadOnlyList<Guid>> answer) =>
        DataActorsTestStore.Links
            .Setup(x => x.WriteAsync(
                It.IsAny<WriteRecordRequest>(),
                null,
                It.IsAny<IReadOnlyList<InboundLinks>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);

    private static void VerifyNoPlainInsert() =>
        DataActorsTestStore.Repository.Verify(
            x => x.InsertAsync(It.IsAny<WriteRecordRequest>(), It.IsAny<CancellationToken>()), Times.Never);
}