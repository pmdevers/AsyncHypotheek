using AsyncHypotheek.Acceptant.Configuration;
using AsyncHypotheek.Acceptant.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddLoggerConfigs();

using var loggerFactory = LoggerFactory.Create(config => config.AddConsole());
var startupLogger = loggerFactory.CreateLogger<Program>();

builder.Services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);

builder
    .AddOptionConfigs(startupLogger)
    .AddInfrastructure(startupLogger)
    .AddServiceConfigs(startupLogger);

var app = builder.Build();

app.UseAppMiddleware();

await app.RunAsync();
