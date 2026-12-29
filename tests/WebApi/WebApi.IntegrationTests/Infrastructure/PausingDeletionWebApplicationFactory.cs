using Dilcore.Blueprints.Core.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

public class PausingDeletionWebApplicationFactory : CustomWebApplicationFactory
{
    public DeletionGate Gate { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(AddPausingSource);
    }

    private void AddPausingSource(IServiceCollection services)
    {
        services.AddSingleton(Gate);
        services.AddScoped<IEntityDependencySource, PausingDependencySource>();
    }
}