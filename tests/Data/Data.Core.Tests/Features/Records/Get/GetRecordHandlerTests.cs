using Dilcore.Data.Core.Tests.Features.Records.Links;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Get;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Dilcore.MultiTenant.Abstractions;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Get;

[TestFixture]
public class GetRecordHandlerTests
{
    private readonly Guid _recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000555", "D");
    private Mock<IEntityDataGrain> _dataGrain = null!;
    private GetRecordHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _dataGrain = new Mock<IEntityDataGrain>();
        var grainFactory = new Mock<IGrainFactory>();
        grainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(_recordId, "acme", null)).Returns(_dataGrain.Object);

        var schema = RecordTestSchemas.Entity("customerOrder", false, RecordTestSchemas.Scalar("added", FieldType.String));
        var context = new EntitySchemaContext { Schema = schema };
        _handler = new GetRecordHandler(
            grainFactory.Object,
            new TenantContext(Guid.CreateVersion7(), "acme", "acme_store"),
            context,
            new RecordLinksFakes(grainFactory, context).Links);
    }

    [Test]
    public async Task Handle_UnknownRecord_ReturnsNotFound()
    {
        // Arrange
        _dataGrain.Setup(g => g.GetAsync("customerOrder")).ReturnsAsync((RecordGrainResult?)null);

        // Act
        var result = await _handler.Handle(Query(), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<NotFoundError>();
    }

    [Test]
    public async Task Handle_StoredRecord_IsAnsweredAsStoredWithItsSystemFields()
    {
        // Arrange
        const string record = """
            {"id":"01950000-0000-7000-8000-000000000555","removed":"x","total":{"$numberDecimal":"5"},
             "address":{"moved":{"$date":"2026-01-02T00:00:00Z"}},
             "lines":[{"owner":{"$uuid":"01950000-0000-7000-8000-000000000001"}}],"empty":{},"nothing":null}
            """;
        _dataGrain.Setup(g => g.GetAsync("customerOrder")).ReturnsAsync(Stored(record));

        // Act
        var result = await _handler.Handle(Query(), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ToString(Formatting.None).ShouldBe(Compact(Expected));
    }

    private const string Expected = """
        {"id":"01950000-0000-7000-8000-000000000555","eTag":"4","createdAt":"1970-01-01T00:00:00.000Z",
         "updatedAt":"1970-01-01T01:00:00.000Z","removed":"x","total":5,"address":{"moved":"2026-01-02T00:00:00Z"},
         "lines":[{"owner":"01950000-0000-7000-8000-000000000001"}],"empty":{},"nothing":null}
        """;

    private static string Compact(string json) => RecordTestSchemas.Read(json).ToString(Formatting.None);

    private GetRecordQuery Query() => new("CustomerOrder", _recordId);

    private static RecordGrainResult Stored(string record) =>
        new()
        {
            ETag = 4,
            CreatedAt = DateTimeOffset.UnixEpoch,
            UpdatedAt = DateTimeOffset.UnixEpoch.AddHours(1),
            Record = RecordTestSchemas.Read(record)
        };
}