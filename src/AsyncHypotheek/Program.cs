using AsyncHypotheek.Configuration;
using AsyncHypotheek.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddServiceDefaults()
    .AddLoggerConfigs();

using var loggerFactory = LoggerFactory.Create(config => config.AddConsole());
var startupLogger = loggerFactory.CreateLogger<Program>();

builder
    .AddOptionConfigs(startupLogger)
    .AddInfrastructure(startupLogger)
    .AddServiceConfigs(startupLogger);

var app = builder.Build();

app.UseAppMiddleware();

await app.RunAsync();

