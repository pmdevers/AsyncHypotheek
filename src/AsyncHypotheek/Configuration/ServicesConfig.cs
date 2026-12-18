using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Features.Channels;
using AsyncHypotheek.Shared.Features.OpenApi;
using FileShare;
using MinimalKafka;
using MinimalKafka.Dashboard;
using MinimalKafka.Serialization;


namespace AsyncHypotheek.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs(ILogger logger)
        {
            var services = builder.Services;
            var configuration = builder.Configuration;

            services.AddAntiforgery();
            services.AddOptions();
            services.AddOpenApi(x =>
            {
                x.WithValueObjects();
            });
            services.AddHealthChecks();

            services.AddMinimalKafkaDashboard();

            services.AddEventChannels();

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
