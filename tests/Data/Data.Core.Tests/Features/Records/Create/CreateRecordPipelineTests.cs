using Newtonsoft.Json.Linq;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dilcore.Data.Core.Tests.Features.Records.Create;

[TestFixture]
public class CreateRecordPipelineTests
{
    private readonly Guid _tenantId = Guid.ParseExact("01950000-0000-7000-8000-000000000444", "D");

    [Test]
    public async Task Send_InvalidRecordPayload_DoesNotCallEntityDataGrain()
    {
        // Arrange
        var grainFactory = new Mock<IGrainFactory>();
        var schemaGrain = new Mock<IEntitySchemaGrain>();
        var schema = RecordTestSchemas.Entity("order", false, RecordTestSchemas.Scalar("total", FieldType.Number));
        schemaGrain.Setup(g => g.GetBySchemaNameAsync("order")).ReturnsAsync(schema);
        grainFactory.Setup(f => f.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenantId), null)).Returns(schemaGrain.Object);
        using var provider = BuildProvider(grainFactory.Object);
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        var result = await mediator.Send(new CreateRecordCommand("order", JObject.Parse("""{"total":"not-a-number"}""")));

        // Assert
        result.IsFailed.ShouldBeTrue();
        grainFactory.Verify(f => f.GetGrain<IEntityDataGrain>(It.IsAny<Guid>(), It.IsAny<string>(), null), Times.Never);
    }

    private ServiceProvider BuildProvider(IGrainFactory grainFactory)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new Mock<IHostEnvironment>().Object);
        services.AddSingleton(grainFactory);
        services.AddSingleton<ITenantContext>(new TenantContext(_tenantId, "acme", "acme_store"));
        services.AddSingleton(new Mock<Dilcore.Data.Core.Abstractions.IRecordLinkRepository>().Object);
        services.AddDataApplication();
        return services.BuildServiceProvider();
    }
}