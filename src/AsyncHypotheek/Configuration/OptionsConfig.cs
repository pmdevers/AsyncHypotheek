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

            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}

