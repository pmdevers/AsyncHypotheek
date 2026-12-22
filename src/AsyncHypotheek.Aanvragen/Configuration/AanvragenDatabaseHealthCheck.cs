using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AsyncHypotheek.Aanvragen.Configuration;

internal sealed class AanvragenDatabaseHealthCheck(IDbContextFactory<AanvragenDbContext> factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var schemaBeschikbaar = await db.Database.SqlQueryRaw<bool>("""
            SELECT (to_regclass('"Dossiers"') IS NOT NULL AND to_regclass('"Verzoeken"') IS NOT NULL
                AND to_regclass('"Personen"') IS NOT NULL AND to_regclass('"Financieringen"') IS NOT NULL
                AND to_regclass('"Outbox"') IS NOT NULL AND to_regclass('dossiernummer') IS NOT NULL) AS "Value"
            """).SingleAsync(cancellationToken);
        return schemaBeschikbaar ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("Aanvragenschema ontbreekt.");
    }
}
