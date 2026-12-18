using AsyncHypotheek.Infrastructure.Storage;
using FileShare;

namespace AsyncHypotheek.Configuration;

public static class OptionConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddOptionConfigs(ILogger logger)
        {
            var services = builder.Services;
            var configuration = builder.Configuration;

            services.Configure<AppDbContextMigrationServiceOptions>(configuration.GetSection(AppDbContextMigrationServiceOptions.SectionName));
            services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);

            var kafkaConnectionString = builder.Configuration.GetConnectionString("kafka");
            if (!string.IsNullOrWhiteSpace(kafkaConnectionString))
            {
                builder.Configuration["Kafka:Common:bootstrap.servers"] = kafkaConnectionString;
            }

            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}

