using AsyncHypotheek.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AsyncHypotheek.FinancieringsOpzet.Infrastructure.Storage;

public static class AppDbContextExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppDbContext(string connectionString)
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            if (!builder.ContainsKey("Timeout"))
            {
                builder.Timeout = 15;
            }

            services.AddDbContext<AppDbContext>((_, options) =>
                options.UseNpgsql(builder.ConnectionString, npgsql => npgsql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(5), null)));
            services.AddScoped<IUnitOfWork>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
            services.AddHostedService<AppDbContextMigrationService>();

            return services;
        }
    }
}
