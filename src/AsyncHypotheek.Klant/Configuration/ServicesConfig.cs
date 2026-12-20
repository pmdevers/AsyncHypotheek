using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Features.Channels;
using AsyncHypotheek.Shared.Features.OpenApi;
using MinimalKafka;
using MinimalKafka.Dashboard;
using MinimalKafka.Serialization;

namespace AsyncHypotheek.Klant.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs(ILogger logger)
        {
            var services = builder.Services;

            services.AddAntiforgery();
            services.AddOptions();
            services.AddOpenApi(x =>
            {
                x.WithValueObjects();
            });

            services.AddHealthChecks();

            services.AddEventChannels(builder.Configuration, new ValueObjectJsonConverter());

            services.AddMinimalKafkaDashboard();
            services.AddMinimalKafka(config =>
            {
                config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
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
