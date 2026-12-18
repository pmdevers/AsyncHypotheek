using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.FinancielePositie.Infrastructure.Storage;

public sealed class AppDbContextMigrationService(IServiceScopeFactory scopeFactory, ILogger<AppDbContextMigrationService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        logger.LogInformation("Applying database migrations for FinancielePositie.");
        await context.Database.MigrateAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
