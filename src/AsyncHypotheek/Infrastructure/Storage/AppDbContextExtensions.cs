using AsyncHypotheek.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Infrastructure.Storage;

public static class AppDbContextExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppDbContext(string connectionString)
        {
            services.AddDbContext<AppDbContext>((_, options) =>
            {
                // Fail fast with a real error instead of hanging until the host is cancelled.
                var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
                if (!connectionString.Contains("Timeout", StringComparison.OrdinalIgnoreCase))
                {
                    builder.Timeout = 15;
                }

                options.UseNpgsql(builder.ConnectionString, npgsql => npgsql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(5), null));
            });

            services.AddOptions<AppDbContextMigrationServiceOptions>();
            services.AddScoped<IDossiernummerTeller, PostgresDossiernummerTeller>();
            services.AddScoped<IUnitOfWork>(x => x.GetRequiredService<AppDbContext>());
            services.AddHostedService<AppDbContextMigrationService>();

            return services;
        }
    }
}
