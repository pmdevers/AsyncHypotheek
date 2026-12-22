using AsyncHypotheek.Aanvragen.Features.Dossiers;
using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Aanvragen.Configuration;

internal static class MiddlewareConfig
{
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Aanvragen:InitializeDatabase"))
            return;

        var ct = app.Lifetime.ApplicationStopping;
        await using var db = await app.Services.GetRequiredService<IDbContextFactory<AanvragenDbContext>>()
            .CreateDbContextAsync(ct);
        await db.Database.EnsureCreatedAsync(ct);
    }

    public static void UseAppMiddleware(this WebApplication app)
    {
        app.MapDossiers();
        app.MapHealthChecks("/ready", new() { Predicate = check => check.Tags.Contains("ready") });
        app.MapHealthChecks("/startup", new() { Predicate = check => check.Tags.Contains("ready") });
        app.MapHealthChecks("/liveness", new() { Predicate = check => check.Tags.Contains("live") });
    }
}
