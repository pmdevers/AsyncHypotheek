using FileShare;

namespace AsyncHypotheek.Adviseur.Configuration;

public static class OptionConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddOptionConfigs(ILogger logger)
        {
            logger.ServicesRegistered("Configuration");

            builder.Services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);

            var kafkaConnectionString = builder.Configuration.GetConnectionString("kafka");
            if (!string.IsNullOrWhiteSpace(kafkaConnectionString))
            {
                builder.Configuration["Kafka:Common:bootstrap.servers"] = kafkaConnectionString;
            }

            return builder;
        }
    }
}
