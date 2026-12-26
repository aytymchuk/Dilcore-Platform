var builder = WebApplication.CreateBuilder(args);
builder.AddAppConfiguration();

builder.Services.AddBffServices(builder.Configuration, builder.Environment);

var app = builder.Build();

app.ConfigureBff();

await app.RunAsync();