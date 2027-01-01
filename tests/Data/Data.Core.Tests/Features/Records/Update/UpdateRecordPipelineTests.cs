using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Update;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Dilcore.MultiTenant.Abstractions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dilcore.Data.Core.Tests.Features.Records.Update;

[TestFixture]
public class UpdateRecordPipelineTests
{
    private readonly Guid _tenantId = Guid.ParseExact("01950000-0000-7000-8000-000000000777", "D");

    [TestCase(true, """{"eTag":"1"}""")]
    [TestCase(false, """{"eTag":"1","total":"bad"}""")]
    public async Task Send_RefusedRequest_DoesNotCallEntityDataGrain(bool isAbstract, string body)
    {
        // Arrange
        var grainFactory = SetupSchema(isAbstract);
        await using var provider = BuildProvider(grainFactory.Object);
        await using var scope = provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var command = new UpdateRecordCommand("order", Guid.CreateVersion7(), RecordTestSchemas.Read(body));

        // Act
        var result = await mediator.Send(command);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>();
        grainFactory.Verify(f => f.GetGrain<IEntityDataGrain>(It.IsAny<Guid>(), It.IsAny<string>(), null), Times.Never);
    }

    private Mock<IGrainFactory> SetupSchema(bool isAbstract)
    {
        var total = RecordTestSchemas.Scalar("total", FieldType.Number);
        var schemaGrain = new Mock<IEntitySchemaGrain>();
        schemaGrain.Setup(g => g.GetBySchemaNameAsync("order"))
            .ReturnsAsync(RecordTestSchemas.Entity("order", isAbstract, total));
        var grainFactory = new Mock<IGrainFactory>();
        grainFactory.Setup(f => f.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenantId), null))
            .Returns(schemaGrain.Object);

        return grainFactory;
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