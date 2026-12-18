using AsyncHypotheek.Klant.Configuration;
using AsyncHypotheek.Klant.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddLoggerConfigs();

using var loggerFactory = LoggerFactory.Create(config => config.AddConsole());
var startupLogger = loggerFactory.CreateLogger<Program>();

builder.Services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);

builder
    .AddOptionConfigs(startupLogger)
    .AddInfrastructure(startupLogger)
    .AddServiceConfigs(startupLogger);

var app = builder.Build();

app.UseAppMiddleware();
app.MapDefaultEndpoints();

await app.RunAsync();
