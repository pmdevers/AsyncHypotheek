using AsyncHypotheek.FinancielePositie.Infrastructure.Kafka;
using AsyncHypotheek.FinancielePositie.Infrastructure.Storage;

namespace AsyncHypotheek.FinancielePositie.Infrastructure;

public static class Extensions
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddInfrastructure()
        {
            var connectionString = builder.Configuration.GetConnectionString("financielepositiedb");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("ConnectionStrings:financielepositiedb is not set in the configuration.");
            }

            builder.Services.AddAppDbContext(connectionString);
            builder.Services.AddMinimalKafkaAggregateStore();

            return builder;
        }
    }
}
