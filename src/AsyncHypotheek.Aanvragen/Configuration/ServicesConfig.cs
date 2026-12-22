using AsyncHypotheek.Aanvragen.Features.Dossiers;
using AsyncHypotheek.Aanvragen.Infrastructure.Kafka;
using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Microsoft.EntityFrameworkCore;
using MinimalKafka;
using MinimalKafka.Serialization;
using Npgsql;

namespace AsyncHypotheek.Aanvragen.Configuration;

internal static class ServicesConfig
{
    public static WebApplicationBuilder AddServiceConfigs(this WebApplicationBuilder builder)
    {
        var database = builder.Configuration.GetConnectionString("aanvragendb")
            ?? throw new InvalidOperationException("ConnectionStrings:aanvragendb ontbreekt.");
        var databaseOptions = new NpgsqlConnectionStringBuilder(database) { IncludeErrorDetail = false };
        builder.Services.AddDbContextFactory<AanvragenDbContext>(options =>
            options.UseNpgsql(databaseOptions.ConnectionString, postgres => postgres.CommandTimeout(15)));
        builder.Services.AddHealthChecks().AddCheck<AanvragenDatabaseHealthCheck>("aanvragendb", tags: ["ready"]);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<AanvragenTransacties>();
        builder.AddDossiers();
        builder.Services.AddSingleton<OutboxRelay>();
        builder.Services.AddHostedService<OutboxWorker>();

        var kafka = builder.Configuration.GetConnectionString("kafka")
            ?? builder.Configuration["Kafka:Common:bootstrap.servers"];
        if (string.IsNullOrWhiteSpace(kafka))
            throw new InvalidOperationException("ConnectionStrings:kafka ontbreekt.");

        var authenticatie = new AanvraagBerichtAuthenticatie(builder.Configuration);
        authenticatie.VereisSleutel(AanvraagBerichtAuthenticatie.PortalKey);
        authenticatie.VereisSleutel(AanvraagBerichtAuthenticatie.FinanceKey);
        builder.Services.AddSingleton(authenticatie);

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

        return builder;
    }
}
