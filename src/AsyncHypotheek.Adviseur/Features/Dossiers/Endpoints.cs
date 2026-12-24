using System.Text.Json.Serialization;
using AsyncHypotheek.Adviseur.Features.Auth;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

public static class DossierErrorCodes
{
    public const string OngeldigeStatus = "ongeldige_status";
    public const string OngeldigeSortering = "ongeldige_sortering";
    public const string OngeldigePaginering = "ongeldige_paginering";
    public const string DossierNietGevonden = "dossier_niet_gevonden";
    public const string OngeldigeInvoer = "ongeldige_invoer";
    public const string RegiseurOnbekend = "regiseur_onbekend";
    public const string RegiseurInactief = "regiseur_inactief";
    public const string HypotheekgeverOnbekend = "hypotheekgever_onbekend";
}

public sealed record DossierRow(
    Guid DossierId, string Dossiernummer, DateTimeOffset AangemaaktOp, string Status,
    string HypotheekgeverNaam, string RegiseurNaam, bool RegiseurInactief, int AantalFinancieringen, long Versie)
{
    public static DossierRow From(DossierOverzicht x)
        => new(x.Id, x.Dossiernummer, x.AangemaaktOp, x.Status.ToString(), x.HypotheekgeverNaam, x.RegiseurNaam, x.RegiseurInactief, x.AantalFinancieringen, x.Versie);
}

public static class ListDossiers
{
    public const string Route = "/";

    public sealed record Response(IReadOnlyList<DossierRow> Items, int Pagina, int Grootte, int Totaal);

    public static async Task<IResult> HandleAsync(
        [FromServices] DossierQueries queries,
        CancellationToken cancellationToken,
        [FromQuery] string? zoek = null,
        [FromQuery] string? sorteer = null,
        [FromQuery] string? status = null,
        [FromQuery] int pagina = 1,
        [FromQuery] int grootte = DossierQueries.StandaardGrootte)
    {
        var sortering = DossierSortering.Achternaam;
        if (!string.IsNullOrEmpty(sorteer))
        {
            if (sorteer.Equals("achternaam", StringComparison.OrdinalIgnoreCase)) sortering = DossierSortering.Achternaam;
            else if (sorteer.Equals("aangemaakt", StringComparison.OrdinalIgnoreCase)) sortering = DossierSortering.Aangemaakt;
            else return Fout(DossierErrorCodes.OngeldigeSortering, "Ongeldige waarde voor sorteer (achternaam of aangemaakt).");
        }

        DossierStatus? statusFilter = null;
        if (!string.IsNullOrEmpty(status))
        {
            // Names only: numeric strings ("1") must not parse into an enum value.
            if (!Enum.GetNames<DossierStatus>().Contains(status, StringComparer.OrdinalIgnoreCase)
                || !Enum.TryParse<DossierStatus>(status, ignoreCase: true, out var parsed))
                return Fout(DossierErrorCodes.OngeldigeStatus, "Ongeldige waarde voor status (Open of OfferteAangevraagd).");
            statusFilter = parsed;
        }

        if (pagina < 1 || grootte < 1 || grootte > DossierQueries.MaxGrootte)
            return Fout(DossierErrorCodes.OngeldigePaginering, $"pagina moet minimaal 1 zijn en grootte tussen 1 en {DossierQueries.MaxGrootte}.");

        var result = await queries.ListAsync(zoek, sortering, statusFilter, pagina, grootte, cancellationToken);
        return TypedResults.Ok(new Response(result.Items.Select(DossierRow.From).ToList(), result.Pagina, result.Grootte, result.Totaal));
    }

    private static IResult Fout(string code, string message)
        => TypedResults.BadRequest(new ApiError(code, message));
}

public static class GetDossier
{
    public const string Route = "/{dossierId:guid}";

    public sealed record Response(
        Guid DossierId, string Dossiernummer, DateTimeOffset AangemaaktOp, string Status,
        Guid? HypotheekgeverId, string HypotheekgeverNaam, string RegiseurNaam, bool RegiseurInactief, int AantalFinancieringen, long Versie)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid[]? FinancieringIds { get; init; }

        public static Response From(DossierOverzicht x)
            => new(x.Id, x.Dossiernummer, x.AangemaaktOp, x.Status.ToString(),
                x.HypotheekgeverId, x.HypotheekgeverNaam, x.RegiseurNaam, x.RegiseurInactief, x.AantalFinancieringen, x.Versie);
    }

    public static async Task<IResult> HandleAsync(
        [FromRoute] Guid dossierId,
        [FromServices] DossierQueries queries,
        CancellationToken cancellationToken)
    {
        var detail = await queries.FindDetailAsync(dossierId, cancellationToken);
        // Unknown and foreign ids are deliberately indistinguishable.
        return detail is null
            ? TypedResults.NotFound(new ApiError(DossierErrorCodes.DossierNietGevonden, "Dossier niet gevonden."))
            : TypedResults.Ok(detail);
    }
}

/// <summary>
/// <c>GET /api/dossiers/stream</c>: SSE of Dossier changes for the signed-in Regiseur only
/// (<see cref="IRegiseurContext"/>, never a parameter). Ends at JWT expiry; the client reconnects
/// after a refresh and refetches (SSE has no history).
/// </summary>
public static class StreamDossiers
{
    public const string Route = "/stream";

    public static async Task HandleAsync(
        HttpContext http,
        [FromServices] IRegiseurContext regiseur,
        [FromServices] AsyncHypotheek.Features.Channels.EventChannel<DossierWijziging> channel,
        [FromServices] TimeProvider time,
        CancellationToken cancellationToken)
    {
        var lifetime = long.TryParse(http.User.FindFirst(AuthClaims.Expires)?.Value, out var exp)
            ? DateTimeOffset.FromUnixTimeSeconds(exp) - time.GetUtcNow()
            : TimeSpan.Zero; // no known expiry: do not stream indefinitely

        http.Response.ContentType = "text/event-stream";
        http.Response.Headers.CacheControl = "no-cache";
        http.Response.Headers["X-Accel-Buffering"] = "no";
        http.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpResponseBodyFeature>()?.DisableBuffering();

        await DossierStream.RunAsync(channel, regiseur.RegiseurId, lifetime, DossierStream.DefaultHeartbeat,
            http.Response.Body, cancellationToken);
    }
}
