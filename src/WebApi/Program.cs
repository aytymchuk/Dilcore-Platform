using Dilcore.Configuration.AspNetCore;
using Dilcore.WebApi.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.AddAppConfiguration();

// Add services to the container
builder.Services
    .AddApiInfrastructure(builder.Configuration)
    .AddAuthenticationServices(builder.Configuration)
    .AddMultiTenancyServices()
    .AddObservability(builder.Configuration, builder.Environment);

// Add domain modules (MediatR handlers, validators, etc.)
builder.AddDomainModules();

// Configure Orleans Silo
builder.Host.AddOrleansConfiguration();

var app = builder.Build();

// Application lifecycle logging
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();

lifetime.ApplicationStarted.Register(LogStarted);
lifetime.ApplicationStopping.Register(LogStopping);
lifetime.ApplicationStopped.Register(LogStopped);

void LogStarted() => logger.LogApplicationStarted();
void LogStopping() => logger.LogApplicationStopping();
void LogStopped() => logger.LogApplicationStopped();

logger.LogStartingApplication();

// Configure middleware pipeline
app.UseCorsPolicy();
app.UseApplicationMiddleware();

// Map application endpoints
app.MapApplicationEndpoints();

await app.RunAsync();

namespace Dilcore.WebApi
{
    public partial class Program { }
}
