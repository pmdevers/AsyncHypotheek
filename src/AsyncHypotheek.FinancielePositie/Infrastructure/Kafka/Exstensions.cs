using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.FinancielePositie.Infrastructure.Kafka;

public static class Exstensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddMinimalKafkaAggregateStore()
        {
            services.AddScoped(typeof(IAggregateStore<,>), typeof(AggregateStore<,>));
            return services;
        }
    }
}
