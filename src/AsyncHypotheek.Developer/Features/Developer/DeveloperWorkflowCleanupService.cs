using Microsoft.Extensions.Options;

namespace AsyncHypotheek.Developer.Features.Developer;

public sealed class DeveloperWorkflowCleanupService(
    IServiceScopeFactory scopeFactory,
    IOptions<DeveloperWorkflowOptions> options,
    ILogger<DeveloperWorkflowCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.CleanupInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<DeveloperWorkflowService>().CleanupAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Developer workflow cleanup failed.");
            }
        }
    }
}
