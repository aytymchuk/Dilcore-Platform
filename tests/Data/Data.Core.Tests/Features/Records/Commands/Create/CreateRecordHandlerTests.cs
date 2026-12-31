using Dilcore.Data.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Moq;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Commands.Create;

[TestFixture]
public class CreateRecordHandlerTests
{
    private readonly Guid _tenantId = Guid.ParseExact("01950000-0000-7000-8000-000000000222", "D");
    private readonly Guid _recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000333", "D");
    private Mock<IGrainFactory> _grainFactory = null!;
    private Mock<IEntityDataGrain> _dataGrain = null!;
    private CreateRecordContext _context = null!;
    private CreateRecordHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _grainFactory = new Mock<IGrainFactory>();
        _dataGrain = new Mock<IEntityDataGrain>();
        var expectedKey = RecordGrainKey.Format(_tenantId, "customerOrder", _recordId);
        _grainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(expectedKey, null)).Returns(_dataGrain.Object);

        var tenantContext = new Mock<ITenantContext>();
        tenantContext.SetupGet(t => t.Id).Returns(_tenantId);
        var resolver = new Mock<ITenantContextResolver>();
        resolver.Setup(r => r.Resolve()).Returns(tenantContext.Object);

        _context = CreateInitializedContext(_recordId);
        _handler = new CreateRecordHandler(new RecordGrainAccessor(_grainFactory.Object, resolver.Object), _context);
    }

    [Test]
    public async Task Handle_AlreadyExists_ReturnsConflictError()
    {
        // Arrange
        _dataGrain.Setup(g => g.CreateAsync(It.IsAny<CreateRecordGrainRequest>()))
            .ReturnsAsync(CreateRecordGrainResult.AlreadyExists());

        // Act
        var result = await _handler.Handle(new CreateRecordCommand("CustomerOrder", "{}"), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ConflictError>();
    }

    [Test]
    public async Task Handle_Success_UsesCanonicalSchemaNameAndBuildsFlatResponse()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 3, 15, 10, 0, 0, TimeSpan.Zero);
        _dataGrain.Setup(g => g.CreateAsync(It.IsAny<CreateRecordGrainRequest>()))
            .ReturnsAsync(CreateRecordGrainResult.Success(_recordId, 1, now, now, """{"title":"Desk"}"""));

        // Act
        var result = await _handler.Handle(new CreateRecordCommand("CustomerOrder", "{}"), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.EntitySchemaName.ShouldBe("customerOrder");
        var body = JObject.Parse(result.Value.Json);
        body["eTag"]!.Value<string>().ShouldBe("1");
        body["notes"]!.Type.ShouldBe(JTokenType.Null);
    }

    private static CreateRecordContext CreateInitializedContext(Guid recordId) =>
        new()
        {
            Schema = RecordTestSchemas.Entity(
                "customerOrder",
                false,
                RecordTestSchemas.Scalar("title", RecordFieldType.String),
                RecordTestSchemas.Scalar("notes", RecordFieldType.String)),
            ValidatedRecord = new ValidatedRecord(recordId, JObject.Parse("""{"title":"Desk"}"""))
        };
}