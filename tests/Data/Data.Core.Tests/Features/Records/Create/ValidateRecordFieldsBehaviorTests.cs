using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Features.Records.Create.Behaviors;
using Dilcore.Data.Core.Features.Records.Shared;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Create;

[TestFixture]
public class ValidateRecordFieldsBehaviorTests
{
    [Test]
    public async Task Handle_InvalidFields_ReturnsValidationErrorsWithoutCallingNext()
    {
        // Arrange
        var context = new CreateRecordContext();
        var schema = RecordTestSchemas.Entity("order", false, RecordTestSchemas.Scalar("total", FieldType.Number));
        var behavior = new ValidateRecordFieldsBehavior(new EntitySchemaContext { Schema = schema }, context, new RecordLinksContext());

        // Act
        var result = await behavior.Handle(new CreateRecordCommand("order", JObject.Parse("""{"total":"bad"}""")), NeverNextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ValidationError>().Path.ShouldBe("total");
        context.ValidatedRecord.ShouldBeNull();
    }

    [Test]
    public async Task Handle_ValidFields_StoresValidatedRecordAndCallsNext()
    {
        // Arrange
        var context = new CreateRecordContext();
        var schema = RecordTestSchemas.Entity("order", false, RecordTestSchemas.Scalar("title", FieldType.String));
        var behavior = new ValidateRecordFieldsBehavior(new EntitySchemaContext { Schema = schema }, context, new RecordLinksContext());

        // Act
        var result = await behavior.Handle(new CreateRecordCommand("order", JObject.Parse("""{"title":"Desk"}""")), OkNextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        context.ValidatedRecord.ShouldNotBeNull();
        context.ValidatedRecord.Data["title"]!.Value<string>().ShouldBe("Desk");
    }

    [Test]
    public async Task Handle_LinkAndFieldErrors_ReturnsBothWithoutCallingNext()
    {
        // Arrange
        var links = new RecordLinksContext { Errors = [new ValidationError("missing") { Path = "customerId" }] };
        var schema = RecordTestSchemas.Entity("order", false, RecordTestSchemas.Scalar("total", FieldType.Number));
        var behavior = new ValidateRecordFieldsBehavior(
            new EntitySchemaContext { Schema = schema }, new CreateRecordContext(), links);
        var command = new CreateRecordCommand("order", JObject.Parse("""{"total":"bad"}"""));

        // Act
        var result = await behavior.Handle(command, NeverNextAsync, CancellationToken.None);

        // Assert
        result.Errors.Select(PathOf).ShouldBe(["total", "customerId"]);
    }

    [Test]
    public async Task Handle_StoredLinks_AddsThemToTheValidatedData()
    {
        // Arrange
        var context = new CreateRecordContext();
        var links = new RecordLinksContext { Own = new JObject { ["customerId"] = "stored" } };
        var schema = RecordTestSchemas.Entity("order");
        var behavior = new ValidateRecordFieldsBehavior(new EntitySchemaContext { Schema = schema }, context, links);

        // Act
        await behavior.Handle(new CreateRecordCommand("order", []), OkNextAsync, CancellationToken.None);

        // Assert
        context.ValidatedRecord!.Data["customerId"]!.Value<string>().ShouldBe("stored");
    }

    [Test]
    public async Task Handle_LinkErrorsOnly_ReturnsThemWithoutCallingNext()
    {
        // Arrange
        var links = new RecordLinksContext { Errors = [new ValidationError("missing") { Path = "customerId" }] };
        var context = new CreateRecordContext();
        var schema = RecordTestSchemas.Entity("order");
        var behavior = new ValidateRecordFieldsBehavior(new EntitySchemaContext { Schema = schema }, context, links);

        // Act
        var result = await behavior.Handle(new CreateRecordCommand("order", []), NeverNextAsync, CancellationToken.None);

        // Assert
        result.Errors.Select(PathOf).ShouldBe(["customerId"]);
        context.ValidatedRecord.ShouldBeNull();
    }

    private static string? PathOf(IError error) => ((ValidationError)error).Path;

    private static Task<Result<CreatedRecord>> NeverNextAsync(CancellationToken _) =>
        throw new InvalidOperationException("Next delegate must not run.");

    private static Task<Result<CreatedRecord>> OkNextAsync(CancellationToken _) =>
        Task.FromResult(Result.Ok(new CreatedRecord("order", Guid.CreateVersion7(), new JObject())));
}