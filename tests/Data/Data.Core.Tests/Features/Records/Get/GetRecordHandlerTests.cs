using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Get;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Dilcore.MultiTenant.Abstractions;
using Moq;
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
        _handler = new GetRecordHandler(
            grainFactory.Object,
            new TenantContext(Guid.CreateVersion7(), "acme", "acme_store"),
            new EntitySchemaContext { Schema = schema });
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
    public async Task Handle_StoredRecord_IsShapedByTheCurrentDefinition()
    {
        // Arrange
        _dataGrain.Setup(g => g.GetAsync("customerOrder")).ReturnsAsync(Stored("""{"removed":"x"}"""));

        // Act
        var result = await _handler.Handle(Query(), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value["eTag"]!.Value<string>().ShouldBe("4");
        result.Value["added"]!.Type.ShouldBe(JTokenType.Null);
        result.Value.ContainsKey("removed").ShouldBeFalse();
    }

    private GetRecordQuery Query() => new("CustomerOrder", _recordId);

    private static RecordGrainResult Stored(string record) =>
        new()
        {
            ETag = 4,
            CreatedAt = DateTimeOffset.UnixEpoch,
            UpdatedAt = DateTimeOffset.UnixEpoch,
            Record = JObject.Parse(record)
        };
}