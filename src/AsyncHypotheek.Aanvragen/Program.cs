using AsyncHypotheek.Aanvragen.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults().AddServiceConfigs();

var app = builder.Build();
await app.InitializeDatabaseAsync();
app.UseAppMiddleware();
app.MapDefaultEndpoints();
await app.RunAsync();
