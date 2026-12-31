using Newtonsoft.Json.Linq;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dilcore.Data.Core.Tests.Features.Records.Commands.Create;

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
        var schema = RecordTestSchemas.Entity("order", false, RecordTestSchemas.Scalar("total", RecordFieldType.Number));
        schemaGrain.Setup(g => g.GetBySchemaNameAsync("order")).ReturnsAsync(schema);
        grainFactory.Setup(f => f.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenantId), null)).Returns(schemaGrain.Object);
        using var provider = BuildProvider(grainFactory.Object);
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        var result = await mediator.Send(new CreateRecordCommand("order", JObject.Parse("""{"total":"not-a-number"}""")));

        // Assert
        result.IsFailed.ShouldBeTrue();
        grainFactory.Verify(f => f.GetGrain<IEntityDataGrain>(It.IsAny<string>(), null), Times.Never);
    }

    private ServiceProvider BuildProvider(IGrainFactory grainFactory)
    {
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.SetupGet(t => t.Id).Returns(_tenantId);
        var resolver = new Mock<ITenantContextResolver>();
        resolver.Setup(r => r.Resolve()).Returns(tenantContext.Object);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new Mock<IHostEnvironment>().Object);
        services.AddSingleton(grainFactory);
        services.AddSingleton(resolver.Object);
        services.AddDataApplication();
        return services.BuildServiceProvider();
    }
}