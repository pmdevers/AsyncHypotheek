using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace AsyncHypotheek.FinancielePositie.Infrastructure.Storage;

internal sealed class FinancielePositieDatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // An empty table is ready too; probe table access without fetching any dossier data.
            await db.Dossierbindingen.AnyAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (NpgsqlException) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("Financiële Positie kan de dossierbindingentabel niet lezen.");
        }
    }
}
