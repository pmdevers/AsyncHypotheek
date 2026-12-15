using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Infrastructure.Channels;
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
            services.AddOpenApi(x =>
            {
                x.CreateSchemaReferenceId = type => type.Type.DeclaringType is { } parentType
                    ? $"{parentType.Name}{type.Type.Name}"
                    : type.Type.Name;
                x.AddSchemaTransformer<ValueObjectSchemaTransformer>();
            });
            services.AddHealthChecks();

            services.AddMinimalKafkaDashboard();

            services.AddSingleton(typeof(EventChannel<>));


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
