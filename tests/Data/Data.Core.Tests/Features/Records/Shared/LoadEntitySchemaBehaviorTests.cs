using Dilcore.Data.Core.Features.Records.Get;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Dilcore.MultiTenant.Abstractions;
using Moq;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Shared;

[TestFixture]
public class LoadEntitySchemaBehaviorTests
{
    private readonly Guid _tenantId = Guid.ParseExact("01950000-0000-7000-8000-000000000111", "D");
    private Mock<IEntitySchemaGrain> _schemaGrain = null!;
    private EntitySchemaContext _context = null!;
    private LoadEntitySchemaBehavior<GetRecordQuery, JObject> _behavior = null!;

    [SetUp]
    public void SetUp()
    {
        _schemaGrain = new Mock<IEntitySchemaGrain>();
        var grainFactory = new Mock<IGrainFactory>();
        grainFactory.Setup(f => f.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenantId), null))
            .Returns(_schemaGrain.Object);

        _context = new EntitySchemaContext();
        _behavior = new LoadEntitySchemaBehavior<GetRecordQuery, JObject>(
            grainFactory.Object, new TenantContext(_tenantId, "acme", "acme_store"), _context);
    }

    [Test]
    public async Task Handle_UnknownEntity_ReturnsNotFoundWithoutCallingNext()
    {
        // Arrange
        _schemaGrain.Setup(g => g.GetBySchemaNameAsync("missing"))
            .ReturnsAsync((EntityDefinitionGrainDto?)null);

        // Act
        var result = await _behavior.Handle(
            new GetRecordQuery("missing", Guid.CreateVersion7()), NeverNextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<NotFoundError>();
    }

    [Test]
    public async Task Handle_FoundEntity_StoresCanonicalSchemaAndInvokesNext()
    {
        // Arrange
        var canonical = RecordTestSchemas.Entity("customerOrder", isAbstract: false);
        _schemaGrain.Setup(g => g.GetBySchemaNameAsync("CustomerOrder"))
            .ReturnsAsync(canonical);

        // Act
        var result = await _behavior.Handle(
            new GetRecordQuery("CustomerOrder", Guid.CreateVersion7()), OkNextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _context.Schema.ShouldBe(canonical);
    }

    private static Task<Result<JObject>> NeverNextAsync(CancellationToken _) =>
        throw new InvalidOperationException("Next delegate must not run.");

    private static Task<Result<JObject>> OkNextAsync(CancellationToken _) =>
        Task.FromResult(Result.Ok(new JObject()));
}