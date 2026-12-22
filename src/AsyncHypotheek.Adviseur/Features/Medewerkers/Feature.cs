using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Adviseur.Features.Medewerkers;

public sealed record MedewerkerItem(Guid Id, string Naam);

/// <summary>
/// Read side of the shared Medewerker list (<c>medewerker_namen</c>). Used by the Regiseur picker and by
/// the reassign feature. Not scoped to the current Medewerker: any Medewerker may be picked.
/// </summary>
public sealed class MedewerkerQueries(AdviseurDbContext db)
{
    public const int MaxResultaten = 20;

    public Task<bool> BestaatAsync(Guid id, CancellationToken cancellationToken)
        => db.MedewerkerNamen.AsNoTracking().AnyAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MedewerkerItem>> ZoekAsync(string? zoek, CancellationToken cancellationToken)
    {
        var query = db.MedewerkerNamen.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(zoek))
        {
            var term = zoek.Trim().ToLower();
            query = query.Where(x => x.Naam.ToLower().Contains(term));
        }
        var rows = await query.OrderBy(x => x.Naam).ThenBy(x => x.Id).Take(MaxResultaten).ToListAsync(cancellationToken);
        return rows.Select(x => new MedewerkerItem(x.Id, x.Naam)).ToList();
    }
}

public static class ListMedewerkers
{
    public const string Route = "/";

    public static async Task<IResult> HandleAsync(
        [FromServices] MedewerkerQueries queries,
        CancellationToken cancellationToken,
        [FromQuery] string? zoek = null)
        => TypedResults.Ok(await queries.ZoekAsync(zoek, cancellationToken));
}

public static class Feature
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddMedewerkersFeature()
        {
            services.AddScoped<MedewerkerQueries>();
            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>Registers <c>GET /api/medewerkers</c> on the authenticated <c>/api</c> group.</summary>
        public WebApplication MapMedewerkers(RouteGroupBuilder api)
        {
            api.MapGroup("medewerkers").WithTags("Medewerkers").MapGet(ListMedewerkers.Route, ListMedewerkers.HandleAsync);
            return app;
        }
    }
}
