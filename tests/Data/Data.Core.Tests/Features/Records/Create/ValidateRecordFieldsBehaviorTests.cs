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

    private static Task<Result<CreatedRecord>> NeverNextAsync(CancellationToken _) =>
        throw new InvalidOperationException("Next delegate must not run.");

    private static Task<Result<CreatedRecord>> OkNextAsync(CancellationToken _) =>
        Task.FromResult(Result.Ok(new CreatedRecord("order", Guid.CreateVersion7(), new JObject())));
}