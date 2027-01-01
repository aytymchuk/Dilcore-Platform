using Dilcore.Data.Core.Features.Records.Create.Behaviors;
using Dilcore.Data.Core.Features.Records.Shared;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Create;

[TestFixture]
public class RefuseAbstractEntityBehaviorTests
{
    [Test]
    public async Task Handle_AbstractEntity_ReturnsValidationErrorWithoutCallingNext()
    {
        // Arrange
        var behavior = CreateBehavior(isAbstract: true);

        // Act
        var result = await behavior.Handle(Command(), NeverNextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ValidationError>();
    }

    [Test]
    public async Task Handle_ConcreteEntity_InvokesNext()
    {
        // Arrange
        var behavior = CreateBehavior(isAbstract: false);

        // Act
        var result = await behavior.Handle(Command(), OkNextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private static RefuseAbstractEntityBehavior CreateBehavior(bool isAbstract) =>
        new(new EntitySchemaContext { Schema = RecordTestSchemas.Entity("baseRecord", isAbstract) });

    private static CreateRecordCommand Command() => new("baseRecord", new JObject());

    private static Task<Result<CreatedRecord>> NeverNextAsync(CancellationToken _) =>
        throw new InvalidOperationException("Next delegate must not run.");

    private static Task<Result<CreatedRecord>> OkNextAsync(CancellationToken _) =>
        Task.FromResult(Result.Ok(new CreatedRecord("baseRecord", Guid.CreateVersion7(), new JObject())));
}