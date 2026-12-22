using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Developer.Infrastructure.Storage;

public sealed class AppDbContextMigrationService(
    IServiceScopeFactory scopeFactory,
    IOptions<AppDbContextMigrationServiceOptions> options,
    ILogger<AppDbContextMigrationService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (options.Value.RecreateOnStartup)
                await db.Database.EnsureDeletedAsync(cancellationToken);
            await db.Database.MigrateAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Developer database migration failed.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
