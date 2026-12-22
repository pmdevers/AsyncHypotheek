using AsyncHypotheek.Developer.Features.Developer;
using AsyncHypotheek.Developer.Infrastructure.Storage;
using FileShare;
using MinimalKafka;

namespace AsyncHypotheek.Developer.Configuration;

public static class OptionConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddOptionConfigs(ILogger logger)
        {
            builder.Services.Configure<AppDbContextMigrationServiceOptions>(
                builder.Configuration.GetSection(AppDbContextMigrationServiceOptions.SectionName));
            builder.Services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);
            builder.Services.Configure<DeveloperWorkflowOptions>(
                builder.Configuration.GetSection(DeveloperWorkflowOptions.SectionName));

            var kafka = builder.Configuration.GetConnectionString("kafka");
            if (!string.IsNullOrWhiteSpace(kafka))
                builder.Configuration["Kafka:Common:bootstrap.servers"] = kafka;

            logger.ServicesRegistered("Configuration");
            return builder;
        }
    }
}
