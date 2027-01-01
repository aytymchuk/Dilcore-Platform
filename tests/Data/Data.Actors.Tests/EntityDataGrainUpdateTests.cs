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
public class EntityDataGrainUpdateTests
{
    private const string Stored = """
        {"id":"01950000-0000-7000-8000-000000000001","name":"Acme","removed":"kept",
         "address":{"city":"Kyiv","geo":{"lat":{"$numberDecimal":"50"},"lon":{"$numberDecimal":"30"}}},
         "lines":[{"amount":{"$numberDecimal":"1"}},{"amount":{"$numberDecimal":"2"}}],
         "since":{"$date":"2026-05-01T10:00:00Z"}}
        """;

    private static readonly DateTimeOffset CreatedAt = new(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = CreatedAt.AddDays(1);

    private readonly List<WriteRecordRequest> _written = [];
    private readonly List<long> _replaced = [];
    private DataActorsClusterFixture _fixture = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new DataActorsClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [SetUp]
    public void SetUp()
    {
        DataActorsTestStore.Reset();
        DataActorsTestStore.Clock.SetUtcNow(Later);
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(Guid.CreateVersion7(), "test-tenant", "test-1234"));
        _written.Clear();
        _replaced.Clear();
        SetupFind();
        SetupUpdate(Result.Ok());
    }

    [TearDown]
    public void TearDown() => RequestContext.Clear();

    [Test]
    public async Task UpdateAsync_CurrentETag_ChangesOnlyTheValuesSent()
    {
        // Act
        var result = await UpdateAsync(3, """{"name":"New"}""");

        // Assert
        var record = result.Record.ShouldNotBeNull();
        var expected = Parse(Stored);
        expected["name"] = "New";
        ShouldBeSame(record.Record, expected);
        ShouldBeSame(_written.ShouldHaveSingleItem().Record, expected);
    }

    [Test]
    public async Task UpdateAsync_CurrentETag_TakesTheTimeAsETagAndSetsUpdatedAt()
    {
        // Act
        var result = await UpdateAsync(3, "{}");

        // Assert
        var record = result.Record.ShouldNotBeNull();
        record.ETag.ShouldBe(Later.ToUnixTimeMilliseconds());
        record.CreatedAt.ShouldBe(CreatedAt);
        record.UpdatedAt.ShouldBe(Later);
        _written.ShouldHaveSingleItem().ETag.ShouldBe(record.ETag);
        _replaced.ShouldHaveSingleItem().ShouldBe(3L);
    }

    [Test]
    public async Task UpdateAsync_TwiceInOneMillisecond_RaisesTheETagBothTimes()
    {
        // Arrange
        var grain = GetGrain(Guid.CreateVersion7());
        var first = await grain.UpdateAsync(Request(3, "{}"));

        // Act
        var second = await grain.UpdateAsync(Request(first.Record!.ETag, "{}"));

        // Assert
        second.Record.ShouldNotBeNull().ETag.ShouldBe(Later.ToUnixTimeMilliseconds() + 1);
        _replaced.ShouldBe([3L, Later.ToUnixTimeMilliseconds()]);
    }

    [Test]
    public async Task UpdateAsync_NestedObject_IsMergedAtAnyDepthAndArraysAreReplaced()
    {
        // Act
        var result = await UpdateAsync(
            3, """{"address":{"geo":{"lat":{"$numberDecimal":"51"}}},"lines":[{"amount":null}]}""");

        // Assert
        var record = result.Record.ShouldNotBeNull().Record;
        ShouldBeSame(record["address"]!, Parse(
            """{"city":"Kyiv","geo":{"lat":{"$numberDecimal":"51"},"lon":{"$numberDecimal":"30"}}}"""));
        record["lines"]!.ToString(Newtonsoft.Json.Formatting.None).ShouldBe("""[{"amount":null}]""");
    }

    [Test]
    public async Task UpdateAsync_Null_SetsAFieldOrAWholeObjectToNull()
    {
        // Act
        var result = await UpdateAsync(3, """{"since":null,"address":null,"lines":null}""");

        // Assert
        var record = result.Record.ShouldNotBeNull().Record;
        record["since"]!.Type.ShouldBe(JTokenType.Null);
        record["address"]!.Type.ShouldBe(JTokenType.Null);
        record["lines"]!.Type.ShouldBe(JTokenType.Null);
    }

    [Test]
    public async Task UpdateAsync_OldETag_IsOutdatedAndWritesNothing()
    {
        // Act
        var result = await UpdateAsync(2, """{"name":"New"}""");

        // Assert
        result.IsOutdated.ShouldBeTrue();
        result.Record.ShouldBeNull();
        _written.ShouldBeEmpty();
    }

    [Test]
    public async Task UpdateAsync_UnknownRecord_ReturnsNotFound()
    {
        // Act
        var result = await UpdateAsync(3, "{}", entity: "order");

        // Assert
        result.IsOutdated.ShouldBeFalse();
        result.Record.ShouldBeNull();
        _written.ShouldBeEmpty();
    }

    [Test]
    public async Task UpdateAsync_RefusedWrite_IsOutdatedAndReadsTheDatabaseAgain()
    {
        // Arrange
        SetupUpdate(Result.Fail(new ConflictError("Outdated.")));
        var grain = GetGrain(Guid.CreateVersion7());

        // Act
        var result = await grain.UpdateAsync(Request(3, """{"name":"New"}"""));
        var read = await grain.GetAsync("customer");

        // Assert
        result.IsOutdated.ShouldBeTrue();
        read.ShouldNotBeNull().Record["name"]!.Value<string>().ShouldBe("Acme");
    }

    private static void ShouldBeSame(JToken actual, JToken expected) =>
        JToken.DeepEquals(actual, expected).ShouldBeTrue(actual.ToString());

    private static JObject Parse(string json)
    {
        using var reader = new Newtonsoft.Json.JsonTextReader(new StringReader(json))
        {
            DateParseHandling = Newtonsoft.Json.DateParseHandling.None
        };
        return JObject.Load(reader);
    }

    private static UpdateRecordGrainRequest Request(long eTag, string changes, string entity = "customer") =>
        new() { EntitySchemaName = entity, ETag = eTag, Changes = Parse(changes) };

    private Task<UpdateRecordGrainResult> UpdateAsync(long eTag, string changes, string entity = "customer") =>
        GetGrain(Guid.CreateVersion7()).UpdateAsync(Request(eTag, changes, entity));

    private IEntityDataGrain GetGrain(Guid recordId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityDataGrain>(recordId, "test-tenant");

    private static void SetupFind()
    {
        DataActorsTestStore.Repository
            .Setup(x => x.FindAsync("order", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<StoredRecord?>(null));
        DataActorsTestStore.Repository
            .Setup(x => x.FindAsync("customer", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(FindStored);
    }

    // A new object each time, as the database answers.
    private static Result<StoredRecord?> FindStored() =>
        Result.Ok<StoredRecord?>(new StoredRecord(3, CreatedAt, CreatedAt, Parse(Stored)));

    private void SetupUpdate(Result answer)
    {
        void Capture(WriteRecordRequest request, long replaced, CancellationToken _)
        {
            _written.Add(request);
            _replaced.Add(replaced);
        }

        DataActorsTestStore.Repository
            .Setup(x => x.UpdateAsync(It.IsAny<WriteRecordRequest>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Callback<WriteRecordRequest, long, CancellationToken>(Capture)
            .ReturnsAsync(answer);
    }
}