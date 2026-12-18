using AsyncHypotheek.Security.Configuration;
using AsyncHypotheek.Security.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddServiceDefaults()
    .AddLoggerConfigs();

using var loggerFactory = LoggerFactory.Create(config => config.AddConsole());
var startupLogger = loggerFactory.CreateLogger<Program>();

startupLogger.LogInformation("Starting AsyncHypotheek.Security");

builder
    .AddOptionConfigs(startupLogger)
    .AddInfrastructure(startupLogger)
    .AddServiceConfigs(startupLogger);

var app = builder.Build();

app.UseAppMiddleware();
app.MapDefaultEndpoints();

await app.RunAsync();

