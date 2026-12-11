using AsyncHypotheek.Infrastructure.Kafka;
using AsyncHypotheek.Infrastructure.Storage;
using FileShare;
using MinimalKafka.Stream.Aggregate;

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

            services.AddScoped(typeof(IAggregateStore<,>), typeof(AggregateStore<,>));


            logger.ServicesRegistered("Infrastructure");

            return builder;
        }
    }
}

