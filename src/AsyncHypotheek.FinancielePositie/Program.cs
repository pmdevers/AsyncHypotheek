using AsyncHypotheek.FinancielePositie.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddServiceDefaults()
    .AddLoggerConfigs()
    .AddServiceConfigs();

var app = builder.Build();

app.UseAppMiddleware();
app.MapDefaultEndpoints();

await app.RunAsync();
