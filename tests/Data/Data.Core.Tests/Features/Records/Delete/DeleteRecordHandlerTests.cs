using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Delete;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Dilcore.MultiTenant.Abstractions;
using Moq;

namespace Dilcore.Data.Core.Tests.Features.Records.Delete;

[TestFixture]
public class DeleteRecordHandlerTests
{
    private readonly Guid _recordId = Guid.ParseExact("01950000-0000-7000-8000-000000000666", "D");
    private Mock<IEntityDataGrain> _dataGrain = null!;
    private DeleteRecordHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _dataGrain = new Mock<IEntityDataGrain>();
        var grainFactory = new Mock<IGrainFactory>();
        grainFactory.Setup(f => f.GetGrain<IEntityDataGrain>(_recordId, "acme", null)).Returns(_dataGrain.Object);

        _handler = new DeleteRecordHandler(
            grainFactory.Object,
            new TenantContext(Guid.CreateVersion7(), "acme", "acme_store"),
            new EntitySchemaContext { Schema = RecordTestSchemas.Entity("customerOrder") });
    }

    [Test]
    public async Task Handle_DeletedRecord_ReturnsItsId()
    {
        // Arrange
        SetupDelete(DeleteRecordGrainResult.Success());

        // Act
        var result = await HandleAsync("2");

        // Assert
        result.Value.ShouldBe(_recordId);
    }

    [Test]
    public async Task Handle_OutdatedETag_ReturnsConflict()
    {
        // Arrange
        SetupDelete(DeleteRecordGrainResult.Outdated());

        // Act
        var result = await HandleAsync("2");

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
    }

    [Test]
    public async Task Handle_UnknownRecord_ReturnsNotFound()
    {
        // Arrange
        SetupDelete(DeleteRecordGrainResult.NotFound());

        // Act
        var result = await HandleAsync("2");

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<NotFoundError>();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("two")]
    [TestCase("-2")]
    public async Task Handle_MissingOrUnreadableETag_IsRefusedAtItsPath(string? eTag)
    {
        // Act
        var result = await HandleAsync(eTag);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>().Path.ShouldBe("eTag");
        _dataGrain.Invocations.ShouldBeEmpty();
    }

    private void SetupDelete(DeleteRecordGrainResult answer) =>
        _dataGrain.Setup(g => g.DeleteAsync("customerOrder", 2)).ReturnsAsync(answer);

    private Task<Result<Guid>> HandleAsync(string? eTag) =>
        _handler.Handle(new DeleteRecordCommand("customerOrder", _recordId, eTag), CancellationToken.None);
}