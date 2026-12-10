using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Features.Users;
using AsyncHypotheek.Infrastructure.Channels;
using FileShare;
using MinimalKafka;
using MinimalKafka.Dashboard;
using MinimalKafka.Stream.Aggregate;


namespace AsyncHypotheek.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs(ILogger logger)
        {
            var services = builder.Services;

            services.AddOptions();
            services.AddOpenApi();
            services.AddHealthChecks();

            services.AddMinimalKafkaDashboard();

            services.AddSingleton(typeof(EventChannel<>));
            services.AddSingleton<IAggregateProjector<User>, UserProjector>();

            services.AddMinimalKafka(config =>
            {
                config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
            });

            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}
