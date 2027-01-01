using MediatR;
using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Features.Records.Update;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Update;

[TestFixture]
public class ValidateRecordChangesBehaviorTests
{
    private UpdateRecordContext _context = null!;
    private RecordLinksContext _links = null!;

    [SetUp]
    public void SetUp()
    {
        _context = new UpdateRecordContext();
        _links = new RecordLinksContext();
    }

    [Test]
    public async Task Handle_ValidValues_KeepsOnlyTheValuesSentThatTheEntityHas()
    {
        // Arrange: the id and the timestamps in a body are ignored, whatever they hold.
        const string body = """
            {"eTag":"7","id":"not-an-id","createdAt":1,"updatedAt":2,"unknown":true,"title":"Desk"}
            """;

        // Act
        var result = await HandleAsync(body);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var changes = _context.Changes.ShouldNotBeNull();
        changes.ETag.ShouldBe(7L);
        changes.Data.ToString(Newtonsoft.Json.Formatting.None).ShouldBe("""{"title":"Desk"}""");
    }

    [TestCase("{}")]
    [TestCase("""{"eTag":null}""")]
    [TestCase("""{"eTag":1}""")]
    [TestCase("""{"eTag":""}""")]
    [TestCase("""{"eTag":"one"}""")]
    [TestCase("""{"eTag":"-1"}""")]
    public async Task Handle_MissingOrUnreadableETag_ReturnsAValidationErrorAtETag(string body)
    {
        // Act
        var result = await HandleAsync(body);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Path.ShouldBe("eTag");
        _context.Changes.ShouldBeNull();
    }

    [Test]
    public async Task Handle_SeveralErrors_ReturnsThemTogetherWithTheirPaths()
    {
        // Act
        var result = await HandleAsync("""{"total":"bad","address":{"city":5}}""");

        // Assert
        result.Errors.Select(PathOf).ShouldBe(["eTag", "total", "address.city"]);
    }

    [Test]
    public async Task Handle_LinkErrors_ReturnsThemWithoutChanges()
    {
        // Arrange
        _links.Errors = [new ValidationError("missing") { Path = "customerId" }];

        // Act
        var result = await HandleAsync("""{"eTag":"7"}""", NeverNextAsync);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Path.ShouldBe("customerId");
        _context.Changes.ShouldBeNull();
    }

    [Test]
    public async Task Handle_StoredLinks_AddsThemToTheChanges()
    {
        // Arrange
        _links.Own = new JObject { ["customerId"] = "stored" };

        // Act
        await HandleAsync("""{"eTag":"7"}""");

        // Assert
        _context.Changes!.Data["customerId"]!.Value<string>().ShouldBe("stored");
    }

    [Test]
    public async Task Handle_LinkAndFieldErrors_ReturnsBothWithoutCallingNext()
    {
        // Arrange
        _links.Errors = [new ValidationError("missing") { Path = "customerId" }];

        // Act
        var result = await HandleAsync("""{"eTag":"7","total":"bad"}""", NeverNextAsync);

        // Assert
        result.Errors.Select(PathOf).ShouldBe(["total", "customerId"]);
    }

    private static string? PathOf(IError error) => ((ValidationError)error).Path;

    private Task<Result<JObject>> HandleAsync(
        string body, RequestHandlerDelegate<Result<JObject>>? next = null)
    {
        var schema = RecordTestSchemas.Entity("order", false, RecordTestSchemas.OrderFields());
        var behavior = new ValidateRecordChangesBehavior(new EntitySchemaContext { Schema = schema }, _context, _links);
        var command = new UpdateRecordCommand("order", Guid.CreateVersion7(), RecordTestSchemas.Read(body));

        return behavior.Handle(command, next ?? OkNextAsync, CancellationToken.None);
    }

    private static Task<Result<JObject>> NeverNextAsync(CancellationToken _) =>
        throw new InvalidOperationException("Next delegate must not run.");

    private static Task<Result<JObject>> OkNextAsync(CancellationToken _) => Task.FromResult(Result.Ok(new JObject()));
}