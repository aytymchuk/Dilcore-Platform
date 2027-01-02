using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Tests.Features.Records.Links;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MultiTenant.Abstractions;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Create;

[TestFixture]
public class CreateRecordHandlerTests
{
    private readonly Guid _tenantId = Guid.ParseExact("01950000-0000-7000-8000-000000000222", "D");
    private readonly Guid _recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000333", "D");
    private Mock<IGrainFactory> _grainFactory = null!;
    private Mock<IEntityDataGrain> _dataGrain = null!;
    private CreateRecordHandler _handler = null!;

    private RecordLinksFakes _fakes = null!;

    [SetUp]
    public void SetUp()
    {
        _grainFactory = new Mock<IGrainFactory>();
        _dataGrain = new Mock<IEntityDataGrain>();
        _grainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(_recordId, "acme", null)).Returns(_dataGrain.Object);

        var tenant = new TenantContext(_tenantId, "acme", "acme_store");
        var context = new CreateRecordContext
        {
            ValidatedRecord = new ValidatedRecord(_recordId, JObject.Parse("""{"title":"Desk"}"""))
        };
        var schema = CreateSchemaContext();
        _fakes = new RecordLinksFakes(_grainFactory, schema);
        _handler = new CreateRecordHandler(
            _grainFactory.Object, tenant, schema, context, _fakes.Context, _fakes.Links);
    }

    [Test]
    public async Task Handle_AlreadyExists_ReturnsConflictError()
    {
        // Arrange
        _dataGrain.Setup(g => g.CreateAsync(It.IsAny<CreateRecordGrainRequest>()))
            .ReturnsAsync(CreateRecordGrainResult.AlreadyExists());

        // Act
        var result = await _handler.Handle(new CreateRecordCommand("CustomerOrder", new JObject()), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ConflictError>();
    }

    [Test]
    public async Task Handle_Success_UsesCanonicalSchemaNameAndAnswersTheRecordAsStored()
    {
        // Arrange
        SetupStored("""{"title":"Desk","total":{"$numberDecimal":"1.50"},"extra":null}""");

        // Act
        var result = await _handler.Handle(new CreateRecordCommand("CustomerOrder", new JObject()), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.EntitySchemaName.ShouldBe("customerOrder");
        result.Value.Body.ToString(Formatting.None).ShouldBe(
            $$"""{"id":"{{_recordId}}","eTag":"1","createdAt":"2026-03-15T10:00:00.000Z","updatedAt":"2026-03-15T10:00:00.000Z","title":"Desk","total":1.50,"extra":null}""");
    }

    [Test]
    public async Task Handle_TakenLink_ReturnsConflictError()
    {
        // Arrange
        SetupRefusal(new LinkRefusal { Field = "lineIds", IsTaken = true });

        // Act
        var result = await _handler.Handle(new CreateRecordCommand("CustomerOrder", new JObject()), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
    }

    [Test]
    public async Task Handle_MissingLink_ReturnsValidationErrorAtTheField()
    {
        // Arrange
        SetupRefusal(new LinkRefusal { Field = "lineIds", Id = _recordId });

        // Act
        var result = await _handler.Handle(new CreateRecordCommand("CustomerOrder", new JObject()), CancellationToken.None);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Path.ShouldBe("lineIds");
    }

    [Test]
    public async Task Handle_LinksThatCannotBeRead_StillAnswersTheCreatedRecord()
    {
        // Arrange
        _fakes.SetupFields(RecordLinksFakes.Computed(), RecordLinksFakes.Stored());
        _fakes.Repository
            .Setup(x => x.FindLinkingAsync(
                "line", "orderId", It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IReadOnlyList<LinkHolder>>(new UnexpectedError("failed")));
        SetupStored("""{"title":"Desk"}""");

        // Act
        var result = await _handler.Handle(new CreateRecordCommand("CustomerOrder", new JObject()), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Body.ContainsKey("lineIds").ShouldBeFalse();
        result.Value.Body.ContainsKey("customerId").ShouldBeTrue();
    }

    private void SetupRefusal(LinkRefusal refusal) =>
        _dataGrain.Setup(g => g.CreateAsync(It.IsAny<CreateRecordGrainRequest>()))
            .ReturnsAsync(CreateRecordGrainResult.Refused(refusal));

    private void SetupStored(string record)
    {
        var now = new DateTimeOffset(2026, 3, 15, 10, 0, 0, TimeSpan.Zero);
        _dataGrain.Setup(g => g.CreateAsync(It.IsAny<CreateRecordGrainRequest>()))
            .ReturnsAsync(CreateRecordGrainResult.Success(1, now, JObject.Parse(record)));
    }

    private static EntitySchemaContext CreateSchemaContext() =>
        new()
        {
            Schema = RecordTestSchemas.Entity(
                "customerOrder",
                false,
                RecordTestSchemas.Scalar("title", FieldType.String),
                RecordTestSchemas.Scalar("notes", FieldType.String))
        };
}