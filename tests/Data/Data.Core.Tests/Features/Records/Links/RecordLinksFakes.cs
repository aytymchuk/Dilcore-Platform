using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MultiTenant.Abstractions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Dilcore.Data.Core.Tests.Features.Records.Links;

/// <summary>The link services over a mocked schema grain and repository.</summary>
internal sealed class RecordLinksFakes
{
    private readonly Mock<IEntitySchemaGrain> _schemaGrain = new();

    public RecordLinksFakes(
        Mock<IGrainFactory>? grainFactory = null,
        EntitySchemaContext? entity = null,
        params RelationshipFieldGrainDto[] fields)
    {
        GrainFactory = grainFactory ?? new Mock<IGrainFactory>();
        var tenant = new TenantContext(Guid.CreateVersion7(), "acme", "acme_store");
        GrainFactory.Setup(f => f.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(tenant.Id), null))
            .Returns(_schemaGrain.Object);
        _schemaGrain.Setup(g => g.GetRelationshipFieldsAsync(It.IsAny<string>())).ReturnsAsync(fields);
        SetupRepository();

        var schema = entity ?? new EntitySchemaContext { Schema = Create.RecordTestSchemas.Entity("order") };
        Reader = new RelationshipFieldsReader(GrainFactory.Object, tenant, schema);
        Links = new RecordLinks(
            Reader, Repository.Object, GrainFactory.Object, tenant, NullLogger<RecordLinks>.Instance);
    }

    public Mock<IGrainFactory> GrainFactory { get; }

    public void SetupFields(params RelationshipFieldGrainDto[] fields) =>
        _schemaGrain.Setup(g => g.GetRelationshipFieldsAsync(It.IsAny<string>())).ReturnsAsync(fields);

    public void SetupEntity(EntityDefinitionGrainDto entity) =>
        _schemaGrain.Setup(g => g.GetBySchemaNameAsync(entity.SchemaName)).ReturnsAsync(entity);

    public Mock<IRecordLinkRepository> Repository { get; } = new();

    public RelationshipFieldsReader Reader { get; }

    public RecordLinks Links { get; }

    public RecordLinksContext Context { get; } = new();

    public static RelationshipFieldGrainDto Stored(string name = "customerId") =>
        new()
        {
            Name = name,
            IsStored = true,
            RelatedEntitySchemaName = "customer",
            CounterpartName = "orderIds"
        };

    public static RelationshipFieldGrainDto Computed(string name = "lineIds", bool isMany = true) =>
        new()
        {
            Name = name,
            IsMany = isMany,
            IsOneToOne = isMany is false,
            RelatedEntitySchemaName = "line",
            CounterpartName = "orderId"
        };

    private void SetupRepository()
    {
        Repository.Setup(x => x.EnsureIndexAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());
        Repository.Setup(x => x.FindExistingAsync(
                It.IsAny<string>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Guid>>([]));
    }
}