using Dilcore.Data.Core.Features.Records.Commands.Create.Behaviors;
using Dilcore.MultiTenant.Abstractions;
using Moq;

namespace Dilcore.Data.Core.Tests.Features.Records.Commands.Create;

[TestFixture]
public class LoadEntitySchemaBehaviorTests
{
    private readonly Guid _tenantId = Guid.ParseExact("01950000-0000-7000-8000-000000000111", "D");
    private Mock<IEntitySchemaGrain> _schemaGrain = null!;
    private CreateRecordContext _context = null!;
    private LoadEntitySchemaBehavior _behavior = null!;

    [SetUp]
    public void SetUp()
    {
        _schemaGrain = new Mock<IEntitySchemaGrain>();
        var grainFactory = new Mock<IGrainFactory>();
        grainFactory.Setup(f => f.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenantId), null))
            .Returns(_schemaGrain.Object);

        var tenantContext = new Mock<ITenantContext>();
        tenantContext.SetupGet(t => t.Id).Returns(_tenantId);
        var resolver = new Mock<ITenantContextResolver>();
        resolver.Setup(r => r.Resolve()).Returns(tenantContext.Object);

        _context = new CreateRecordContext();
        _behavior = new LoadEntitySchemaBehavior(new RecordGrainAccessor(grainFactory.Object, resolver.Object), _context);
    }

    [Test]
    public async Task Handle_UnknownEntity_ReturnsNotFoundWithoutCallingNext()
    {
        // Arrange
        _schemaGrain.Setup(g => g.GetBySchemaNameAsync("missing"))
            .ReturnsAsync(EntitySchemaGrainResult.NotFound("Not found"));

        // Act
        var result = await _behavior.Handle(new CreateRecordCommand("missing", "{}"), NeverNextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<NotFoundError>();
    }

    [Test]
    public async Task Handle_AbstractEntity_ReturnsValidationErrorWithoutCallingNext()
    {
        // Arrange
        var abstractSchema = RecordTestSchemas.Entity("baseRecord", isAbstract: true);
        _schemaGrain.Setup(g => g.GetBySchemaNameAsync("baseRecord"))
            .ReturnsAsync(EntitySchemaGrainResult.Found(abstractSchema));

        // Act
        var result = await _behavior.Handle(new CreateRecordCommand("baseRecord", "{}"), NeverNextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ValidationError>();
    }

    [Test]
    public async Task Handle_FoundConcreteEntity_StoresCanonicalSchemaAndInvokesNext()
    {
        // Arrange
        var canonical = RecordTestSchemas.Entity("customerOrder", isAbstract: false);
        _schemaGrain.Setup(g => g.GetBySchemaNameAsync("CustomerOrder"))
            .ReturnsAsync(EntitySchemaGrainResult.Found(canonical));

        // Act
        var result = await _behavior.Handle(new CreateRecordCommand("CustomerOrder", "{}"), OkNextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _context.Schema.ShouldBe(canonical);
    }

    private static Task<Result<CreatedRecord>> NeverNextAsync(CancellationToken _) =>
        throw new InvalidOperationException("Next delegate must not run.");

    private static Task<Result<CreatedRecord>> OkNextAsync(CancellationToken _) =>
        Task.FromResult(Result.Ok(new CreatedRecord("customerOrder", Guid.CreateVersion7(), "{}")));
}