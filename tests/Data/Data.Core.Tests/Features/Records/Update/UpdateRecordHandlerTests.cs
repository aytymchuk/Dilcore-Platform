using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Core.Tests.Features.Records.Links;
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

    private RecordLinksFakes _fakes = null!;

    [SetUp]
    public void SetUp()
    {
        _dataGrain = new Mock<IEntityDataGrain>();
        var grainFactory = new Mock<IGrainFactory>();
        grainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(_recordId, "acme", null)).Returns(_dataGrain.Object);

        var schema = new EntitySchemaContext { Schema = RecordTestSchemas.Entity("customerOrder") };
        _fakes = new RecordLinksFakes(grainFactory, schema);
        _handler = new UpdateRecordHandler(
            grainFactory.Object,
            new TenantContext(Guid.CreateVersion7(), "acme", "acme_store"),
            schema,
            new UpdateRecordContext { Changes = new ValidatedChanges(2, new JObject { ["title"] = "Desk" }) },
            _fakes.Context,
            _fakes.Links);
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

    [Test]
    public async Task Handle_TakenLink_ReturnsConflict()
    {
        // Arrange
        SetupUpdate(UpdateRecordGrainResult.Refused(new LinkRefusal { IsTaken = true }));

        // Act
        var result = await HandleAsync();

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
    }

    [Test]
    public async Task Handle_SuccessWithLinks_SendsThemReloadsTheChangedRecordsAndAnswersBothSides()
    {
        // Arrange
        var line = Guid.CreateVersion7();
        var lineGrain = SetupLine(line);
        _fakes.Context.Inbound = [new InboundLinkSet("lineIds", "line", "orderId", [line])];
        SetupUpdate(UpdateRecordGrainResult.Success(Stored()) with { ChangedRecords = [line] });

        // Act
        var result = await HandleAsync();

        // Assert
        result.Value["lineIds"]!.Single().ToString().ShouldBe(line.ToString("D"));
        lineGrain.Verify(g => g.ReloadAsync(), Times.Once);
        _dataGrain.Verify(g => g.UpdateAsync(It.Is<UpdateRecordGrainRequest>(r => r.Links == _fakes.Context.Inbound)));
    }

    [Test]
    public async Task Handle_LinksThatCannotBeRead_StillAnswersTheUpdatedRecord()
    {
        // Arrange
        _fakes.SetupFields(RecordLinksFakes.Computed());
        _fakes.Repository
            .Setup(x => x.FindLinkingAsync(
                "line", "orderId", It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IReadOnlyList<LinkHolder>>(new UnexpectedError("failed")));
        SetupUpdate(UpdateRecordGrainResult.Success(Stored()));

        // Act
        var result = await HandleAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ContainsKey("eTag").ShouldBeTrue();
        result.Value.ContainsKey("lineIds").ShouldBeFalse();
    }

    private Mock<IEntityDataGrain> SetupLine(Guid line)
    {
        var grain = new Mock<IEntityDataGrain>();
        _fakes.GrainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(line, "acme", null)).Returns(grain.Object);
        _fakes.SetupFields(RecordLinksFakes.Computed());
        _fakes.Repository
            .Setup(x => x.FindLinkingAsync(
                "line", "orderId", It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<LinkHolder>>([new LinkHolder(line, Guid.Empty)]));
        return grain;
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