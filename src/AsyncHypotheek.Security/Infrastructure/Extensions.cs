using AsyncHypotheek.Security.Infrastructure.Kafka;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Security.Infrastructure;

public static class Extensions
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddInfrastructure(ILogger logger)
        {
            var services = builder.Services;
            var configuration = builder.Configuration;

            var connectionString = configuration.GetConnectionString("securitydb");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("ConnectionStrings:securitydb is not set in the configuration.");

            services.AddAppDbContext(connectionString);
            services.AddMinimalKafkaAggregateStore();

            logger.ServicesRegistered("Security.Infrastructure");

            return builder;
        }
    }
}
