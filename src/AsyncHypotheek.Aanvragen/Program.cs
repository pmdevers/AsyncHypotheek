using AsyncHypotheek.Aanvragen.Configuration;
using AsyncHypotheek.Aanvragen.Features.Dossiers;
using AsyncHypotheek.Aanvragen.Infrastructure.Kafka;
using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using MinimalKafka;
using MinimalKafka.Serialization;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

var database = builder.Configuration.GetConnectionString("aanvragendb")
    ?? throw new InvalidOperationException("ConnectionStrings:aanvragendb ontbreekt.");
var databaseOptions = new NpgsqlConnectionStringBuilder(database) { IncludeErrorDetail = false };
builder.Services.AddDbContextFactory<AanvragenDbContext>(options =>
    options.UseNpgsql(databaseOptions.ConnectionString, postgres => postgres.CommandTimeout(15)));
builder.Services.AddHealthChecks().AddCheck<AanvragenDatabaseHealthCheck>("aanvragendb", tags: ["ready"]);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AanvragenTransacties>();
builder.Services.AddSingleton<DossierVerwerking>();
builder.Services.AddSingleton<Bronprojecties>();
builder.Services.AddSingleton<OutboxRelay>();
builder.Services.AddHostedService<OutboxWorker>();

var kafka = builder.Configuration.GetConnectionString("kafka")
    ?? builder.Configuration["Kafka:Common:bootstrap.servers"];
if (string.IsNullOrWhiteSpace(kafka))
    throw new InvalidOperationException("ConnectionStrings:kafka ontbreekt.");

builder.Services.AddMinimalKafka(config =>
{
    config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
    config.WithGroupId("async-hypotheek-aanvragen");
    config.WithConfiguration(options =>
    {
        options.Common["bootstrap.servers"] = kafka;
        options.Consumer["auto.offset.reset"] = "earliest";
        options.Consumer["allow.auto.create.topics"] = "false";
        options.Producer["enable.idempotence"] = "true";
        options.Producer["acks"] = "all";
        options.Producer["message.timeout.ms"] = "10000";
    });
    config.WithJsonSerializer(configureSerializer: options => options.PropertyNameCaseInsensitive = true);
});

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Aanvragen:InitializeDatabase"))
{
    await using var db = await app.Services.GetRequiredService<IDbContextFactory<AanvragenDbContext>>()
        .CreateDbContextAsync(app.Lifetime.ApplicationStopping);
    await db.Database.EnsureCreatedAsync(app.Lifetime.ApplicationStopping);
}

DossierTopics.Map(app);
app.MapHealthChecks("/ready", new() { Predicate = check => check.Tags.Contains("ready") });
app.MapHealthChecks("/startup", new() { Predicate = check => check.Tags.Contains("ready") });
app.MapHealthChecks("/liveness", new() { Predicate = check => check.Tags.Contains("live") });
app.MapDefaultEndpoints();
await app.RunAsync();
