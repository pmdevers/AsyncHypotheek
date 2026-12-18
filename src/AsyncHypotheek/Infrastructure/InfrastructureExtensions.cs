using AsyncHypotheek.Infrastructure.Storage;
using FileShare;

namespace AsyncHypotheek.Infrastructure;

public static class InfastructureExtensions
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddInfrastructure(ILogger logger)
        {
            var configuration = builder.Configuration;
            var services = builder.Services;

            var connectionString = configuration.GetConnectionString("appdb")
                ?? throw new InvalidOperationException("DefaultConnection is not set in the configuration.");

            services.AddAppDbContext(connectionString);




            logger.ServicesRegistered("Infrastructure");

            return builder;
        }
    }
}

