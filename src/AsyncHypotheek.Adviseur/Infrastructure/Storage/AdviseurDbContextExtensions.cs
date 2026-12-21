using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Adviseur.Infrastructure.Storage;

public static class AdviseurDbContextExtensions
{
    public const string ConnectionName = "adviseurdb";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAdviseurDbContext(string connectionString)
        {
            services.AddDbContext<AdviseurDbContext>((_, options) =>
            {
                // Fail fast with a real error instead of hanging until the host is cancelled.
                var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
                if (!connectionString.Contains("Timeout", StringComparison.OrdinalIgnoreCase))
                {
                    builder.Timeout = 15;
                }

                options.UseNpgsql(builder.ConnectionString, npgsql => npgsql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(5), null));
            });

            services.AddHostedService<AdviseurDbMigrationService>();

            return services;
        }
    }
}

/// <summary>Applies pending migrations at startup, before the Kafka consumers start (hosted services start in order).</summary>
public sealed class AdviseurDbMigrationService(
    IServiceScopeFactory scopeFactory,
    ILogger<AdviseurDbMigrationService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AdviseurDbContext>();
        logger.LogInformation("Applying pending Adviseur database migrations...");
        await db.Database.MigrateAsync(cancellationToken);
        logger.LogInformation("Adviseur database migrations applied.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
