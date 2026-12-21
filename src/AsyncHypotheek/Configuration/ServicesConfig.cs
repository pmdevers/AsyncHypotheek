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

            services.AddAntiforgery();
            services.AddOptions();
            services.AddSingleton(TimeProvider.System);
            services.AddOpenApi(x =>
            {
                x.WithValueObjects();
            });
            services.AddHealthChecks();

            services.AddMinimalKafkaDashboard();
            services.AddScoped(
                typeof(MinimalKafka.Stream.Aggregate.IAggregateStore<,>),
                typeof(AsyncHypotheek.Infrastructure.Kafka.AggregateStore<,>));

            services.AddEventChannels(builder.Configuration, new ValueObjectJsonConverter());

            services.AddMinimalKafka(config =>
            {
                config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
                config.WithJsonSerializer(configureSerializer: x =>
                {
                    x.Converters.Add(new ValueObjectJsonConverter());
                });
                config.WithClaimCheck();
            });

            if (builder.Environment.IsDevelopment())
            {
                services.Configure<AsyncHypotheek.Features.Medewerkers.MedewerkerSeedOptions>(
                    builder.Configuration.GetSection(AsyncHypotheek.Features.Medewerkers.MedewerkerSeedOptions.SectionName));
                services.AddHostedService<AsyncHypotheek.Features.Medewerkers.DevelopmentSeed>();
            }

            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}
