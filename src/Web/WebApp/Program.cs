using Dilcore.Configuration.AspNetCore;
using Dilcore.WebApp.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.AddAppConfiguration();

builder.Services.AddWebAppServices(builder.Configuration, builder.Environment);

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

app.ConfigureWebApp();

await app.RunAsync();
