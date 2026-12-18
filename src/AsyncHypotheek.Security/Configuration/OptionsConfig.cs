using MinimalKafka;

namespace AsyncHypotheek.Security.Configuration;

public static class OptionConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddOptionConfigs(ILogger logger)
        {
            var services = builder.Services;
            var configuration = builder.Configuration;

            services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);
            services.Configure<KafkaOptions>(x =>
            {
                var kafkaConnectionString = configuration.GetConnectionString("kafka");
                if (!string.IsNullOrWhiteSpace(kafkaConnectionString))
                {
                    x.Common["bootstrap.servers"] = kafkaConnectionString;
                }
            });

            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}

