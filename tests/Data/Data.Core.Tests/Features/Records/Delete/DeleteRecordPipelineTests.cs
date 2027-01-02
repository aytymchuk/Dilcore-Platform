using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Delete;
using Dilcore.Data.Core.Tests.Features.Records.Create;
using Dilcore.MultiTenant.Abstractions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dilcore.Data.Core.Tests.Features.Records.Delete;

[TestFixture]
public class DeleteRecordPipelineTests
{
    private readonly Guid _tenantId = Guid.ParseExact("01950000-0000-7000-8000-000000000777", "D");

    [Test]
    public async Task Send_UnknownEntity_ReturnsNotFoundBeforeTheETagIsRead()
    {
        // Act
        var (result, grainFactory) = await SendAsync("nothing", eTag: null);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<NotFoundError>();
        VerifyNoRecordGrain(grainFactory);
    }

    [Test]
    public async Task Send_AbstractEntity_IsRefused()
    {
        // Act
        var (result, grainFactory) = await SendAsync("order", eTag: "1");

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>();
        VerifyNoRecordGrain(grainFactory);
    }

    private static void VerifyNoRecordGrain(Mock<IGrainFactory> grainFactory) =>
        grainFactory.Verify(f => f.GetGrain<IEntityDataGrain>(It.IsAny<Guid>(), It.IsAny<string>(), null), Times.Never);

    private async Task<(Result<Guid> Result, Mock<IGrainFactory> GrainFactory)> SendAsync(string entity, string? eTag)
    {
        var grainFactory = SetupAbstractOrder();
        await using var provider = BuildProvider(grainFactory.Object);
        await using var scope = provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var result = await mediator.Send(new DeleteRecordCommand(entity, Guid.CreateVersion7(), eTag));

        return (result, grainFactory);
    }

    private Mock<IGrainFactory> SetupAbstractOrder()
    {
        var schemaGrain = new Mock<IEntitySchemaGrain>();
        schemaGrain.Setup(g => g.GetBySchemaNameAsync("order"))
            .ReturnsAsync(RecordTestSchemas.Entity("order", isAbstract: true));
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