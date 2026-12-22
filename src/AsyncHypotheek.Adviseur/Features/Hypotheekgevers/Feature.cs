using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinimalKafka.Producing;

namespace AsyncHypotheek.Adviseur.Features.Hypotheekgevers;

/// <summary>
/// Local declaration of the event on <c>hypotheekgever-events</c> (key: <see cref="HypotheekgeverId"/>),
/// owned by the main API. <c>Id</c> must equal the key or the projector rejects the event.
/// </summary>
public sealed record HypotheekgeverCreated(HypotheekgeverId Id, string? Voornaam = null, string? Achternaam = null);

public sealed record HypotheekgeverItem(Guid Id, string Naam);

public static class HypotheekgeverErrorCodes
{
    public const string OngeldigeInvoer = "ongeldige_invoer";
}

/// <summary>Read side of the Hypotheekgever list (<c>hypotheekgever_namen</c>).</summary>
public sealed class HypotheekgeverQueries(AdviseurDbContext db)
{
    public const int MaxResultaten = 20;

    public Task<bool> BestaatAsync(Guid id, CancellationToken cancellationToken)
        => db.HypotheekgeverNamen.AsNoTracking().AnyAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<HypotheekgeverItem>> ZoekAsync(string? zoek, CancellationToken cancellationToken)
    {
        var query = db.HypotheekgeverNamen.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(zoek))
        {
            var term = zoek.Trim().ToLower();
            query = query.Where(x => x.Naam.ToLower().Contains(term));
        }
        var rows = await query.OrderBy(x => x.Achternaam.ToLower()).ThenBy(x => x.Naam).ThenBy(x => x.Id)
            .Take(MaxResultaten).ToListAsync(cancellationToken);
        return rows.Select(x => new HypotheekgeverItem(x.Id, x.Naam)).ToList();
    }
}

public static class ListHypotheekgevers
{
    public const string Route = "/";

    public static async Task<IResult> HandleAsync(
        [FromServices] HypotheekgeverQueries queries,
        CancellationToken cancellationToken,
        [FromQuery] string? zoek = null)
        => TypedResults.Ok(await queries.ZoekAsync(zoek, cancellationToken));
}

/// <summary>
/// <c>POST /api/hypotheekgevers</c>: produces <see cref="HypotheekgeverCreated"/> and answers 202. The row appears in
/// the list once the <c>hypotheekgevers</c> state consumer has processed it (asynchronously). No duplicate detection.
/// </summary>
public static class CreateHypotheekgever
{
    public const string Route = "/";
    public const string EventsTopic = "hypotheekgever-events";
    public const int MaxLengte = 100;

    public sealed record Request(string? Voornaam, string? Achternaam);

    public sealed record Response(Guid HypotheekgeverId);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromBody] Request? request,
        CancellationToken cancellationToken)
    {
        var voornaam = request?.Voornaam?.Trim();
        var achternaam = request?.Achternaam?.Trim();
        if (string.IsNullOrEmpty(voornaam) || string.IsNullOrEmpty(achternaam)
            || voornaam.Length > MaxLengte || achternaam.Length > MaxLengte)
            return TypedResults.BadRequest(new ApiError(HypotheekgeverErrorCodes.OngeldigeInvoer,
                $"voornaam en achternaam zijn verplicht (maximaal {MaxLengte} tekens)."));

        var id = HypotheekgeverId.New();
        await producer.ProduceAsync(EventsTopic, id, new HypotheekgeverCreated(id, voornaam, achternaam),
            cancellationToken: cancellationToken);

        return TypedResults.Accepted($"/api/hypotheekgevers/{id}", new Response(id));
    }
}

public static class Feature
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddHypotheekgeversFeature()
        {
            services.AddScoped<HypotheekgeverQueries>();
            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>Registers <c>/api/hypotheekgevers</c> on the authenticated <c>/api</c> group.</summary>
        public WebApplication MapHypotheekgevers(RouteGroupBuilder api)
        {
            var group = api.MapGroup("hypotheekgevers").WithTags("Hypotheekgevers");
            group.MapGet(ListHypotheekgevers.Route, ListHypotheekgevers.HandleAsync);
            group.MapPost(CreateHypotheekgever.Route, CreateHypotheekgever.HandleAsync);
            return app;
        }
    }
}
