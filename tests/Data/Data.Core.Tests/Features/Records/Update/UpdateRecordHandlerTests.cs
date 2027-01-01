using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Features.Records.Update;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Dilcore.MultiTenant.Abstractions;
using Moq;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Update;

[TestFixture]
public class UpdateRecordHandlerTests
{
    private readonly Guid _recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000666", "D");
    private Mock<IEntityDataGrain> _dataGrain = null!;
    private UpdateRecordHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _dataGrain = new Mock<IEntityDataGrain>();
        var grainFactory = new Mock<IGrainFactory>();
        grainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(_recordId, "acme", null)).Returns(_dataGrain.Object);

        _handler = new UpdateRecordHandler(
            grainFactory.Object,
            new TenantContext(Guid.CreateVersion7(), "acme", "acme_store"),
            new EntitySchemaContext { Schema = RecordTestSchemas.Entity("customerOrder") },
            new UpdateRecordContext { Changes = new ValidatedChanges(2, new JObject { ["title"] = "Desk" }) });
    }

    [Test]
    public async Task Handle_ChangedRecord_IsAnsweredAsStored()
    {
        // Arrange
        SetupUpdate(UpdateRecordGrainResult.Success(Stored()));

        // Act
        var result = await HandleAsync();

        // Assert
        var body = result.Value;
        body["id"]!.Value<string>().ShouldBe(_recordId.ToString("D"));
        body["eTag"]!.Value<string>().ShouldBe("3");
        body["removed"]!.Value<string>().ShouldBe("x");
    }

    [Test]
    public async Task Handle_OutdatedETag_ReturnsConflict()
    {
        // Arrange
        SetupUpdate(UpdateRecordGrainResult.Outdated());

        // Act
        var result = await HandleAsync();

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
    }

    [Test]
    public async Task Handle_UnknownRecord_ReturnsNotFound()
    {
        // Arrange
        SetupUpdate(UpdateRecordGrainResult.NotFound());

        // Act
        var result = await HandleAsync();

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<NotFoundError>();
    }

    private static RecordGrainResult Stored() =>
        new()
        {
            ETag = 3,
            CreatedAt = DateTimeOffset.UnixEpoch,
            UpdatedAt = DateTimeOffset.UnixEpoch.AddHours(1),
            Record = JObject.Parse("""{"title":"Desk","removed":"x"}""")
        };

    private void SetupUpdate(UpdateRecordGrainResult answer) =>
        _dataGrain
            .Setup(g => g.UpdateAsync(It.Is<UpdateRecordGrainRequest>(r => r.EntitySchemaName == "customerOrder" && r.ETag == 2)))
            .ReturnsAsync(answer);

    private Task<Result<JObject>> HandleAsync() =>
        _handler.Handle(new UpdateRecordCommand("customerOrder", _recordId, new JObject()), CancellationToken.None);
}