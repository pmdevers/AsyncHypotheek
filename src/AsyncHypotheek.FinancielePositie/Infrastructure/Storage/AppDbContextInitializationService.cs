using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.FinancielePositie.Infrastructure.Storage;

internal sealed class AppDbContextInitializationService(IServiceScopeFactory scopeFactory, IConfiguration configuration)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (configuration.GetValue<bool>("Aanvragen:InitializeDatabase"))
            await context.Database.EnsureCreatedAsync(cancellationToken);

        // EnsureCreated is not a migration and will not fill in missing tables in an existing schema.
        await context.Dossierbindingen.AsNoTracking().OrderBy(x => x.FinancieringId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
