using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Infrastructure.Kafka;
using Microsoft.EntityFrameworkCore;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Infrastructure.Storage;

public static class AppDbContextExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppDbContext(string connectionString)
        {
            services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            {
                options.UseNpgsql(connectionString);
            });

            services.AddOptions<AppDbContextMigrationServiceOptions>();
            services.AddScoped<IUnitOfWork>(x => x.GetRequiredService<AppDbContext>());
            services.AddScoped(typeof(IAggregateStore<,>), typeof(AggregateStore<,>));
            //services.AddHostedService<AppDbContextMigrationService>();

            return services;
        }
    }
}
