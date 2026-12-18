using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Security.Infrastructure.Storage;


public class AppDbContextMigrationService(
    IServiceScopeFactory scopeFactory,
    IOptions<AppDbContextMigrationServiceOptions> options,
    ILogger<AppDbContextMigrationService> logger)
    : IHostedService
{
    public AppDbContextMigrationServiceOptions Options { get; } = options.Value;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (Options.RecreateOnStartup)
            {
                logger.DroppingDatabaseForFreshStart();
                await dbContext.Database.EnsureDeletedAsync(cancellationToken);
                logger.DatabaseDropped();
            }

            logger.ApplyingPendingDatabaseMigrations();
            await dbContext.Database.MigrateAsync(cancellationToken);
            logger.DatabaseMigrationsAppliedSuccessfully();

            if (Options.RecreateOnStartup)
            {
                await SeedInitialDataAsync(dbContext, cancellationToken);
            }

        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.DatabaseSeedingError(ex);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task SeedInitialDataAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
