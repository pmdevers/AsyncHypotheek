using AsyncHypotheek.Adviseur.Domain.Abstractions;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Hypotheekgevers;
using AsyncHypotheek.Adviseur.Features.Medewerkers;
using AsyncHypotheek.Features.Channels;
using FileShare;
using MinimalKafka;
using MinimalKafka.Dashboard;
using MinimalKafka.Serialization;

namespace AsyncHypotheek.Adviseur.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs(ILogger logger)
        {
            var services = builder.Services;

            services.AddAuthFeature(builder.Configuration);
            services.AddDossiersFeature();
            services.AddHypotheekgeversFeature();
            services.AddMedewerkersFeature();
            services.AddAntiforgery();
            services.AddOptions();
            services.AddOpenApi(x =>
            {
                x.CreateSchemaReferenceId = type => type.Type.DeclaringType is { } parentType
                    ? $"{parentType.Name}{type.Type.Name}"
                    : type.Type.Name;
                x.AddSchemaTransformer<ValueObjectSchemaTransformer>();
            });

            services.AddHealthChecks();

            services.AddEventChannels(builder.Configuration, new ValueObjectJsonConverter());

            services.AddMinimalKafkaDashboard();
            services.AddMinimalKafka(config =>
            {
                config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
                if (builder.Configuration.GetValue<bool>(DossierVerzoeken.EnabledKey))
                {
                    config.WithConfiguration(options =>
                    {
                        options.Producer["acks"] = "all";
                        options.Producer["enable.idempotence"] = "true";
                        options.Consumer["group.id"] = builder.Configuration["Kafka:Consumer:group.id"]
                            ?? "asynchypotheek-adviseur-aanvragen";
                        options.Consumer["auto.offset.reset"] = "earliest";
                    });
                }
                config.WithJsonSerializer(configureSerializer: x =>
                {
                    x.Converters.Add(new ValueObjectJsonConverter());
                });
                config.WithClaimCheck();
            });

            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}
