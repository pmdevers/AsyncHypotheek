using AsyncHypotheek.Developer.Infrastructure.Storage;
using FileShare;

namespace AsyncHypotheek.Developer.Infrastructure;

public static class Extensions
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddInfrastructure(ILogger logger)
        {
            var connectionString = builder.Configuration.GetConnectionString("developerdb");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("ConnectionStrings:developerdb is not set in the configuration.");

            builder.Services.AddAppDbContext(connectionString);
            logger.ServicesRegistered("Developer.Infrastructure");
            return builder;
        }
    }
}
