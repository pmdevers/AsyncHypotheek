using AsyncHypotheek.FinancieringsOpzet.Infrastructure.Kafka;
using AsyncHypotheek.FinancieringsOpzet.Infrastructure.Storage;

namespace AsyncHypotheek.FinancieringsOpzet.Infrastructure;

public static class Extensions
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddInfrastructure()
        {
            var connectionString = builder.Configuration.GetConnectionString("financieringsopzetdb");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("ConnectionStrings:financieringsopzetdb is not set in the configuration.");
            }

            builder.Services.AddAppDbContext(connectionString);
            builder.Services.AddMinimalKafkaAggregateStore();

            return builder;
        }
    }
}
