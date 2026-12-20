using AsyncHypotheek.FinancieringsOpzet.Configuration;
using AsyncHypotheek.FinancieringsOpzet.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddServiceDefaults()
    .AddLoggerConfigs()
    .AddInfrastructure()
    .AddServiceConfigs();

var app = builder.Build();

app.UseAppMiddleware();
app.MapDefaultEndpoints();

await app.RunAsync();
